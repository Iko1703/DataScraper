using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using WBCardGuru.Bot.Models;

namespace WBCardGuru.Bot.Services;

public class MarketAnalysisService
{
    private readonly MarketplaceSearchService _searchService;
    private readonly WildberriesParserService _wbParser;
    private readonly OzonParserService _ozonParser;
    private readonly ReviewAnalysisService _reviewService;
    private readonly OpenRouterService _aiService;
    private readonly ILogger<MarketAnalysisService> _logger;

    public MarketAnalysisService(
        MarketplaceSearchService searchService,
        WildberriesParserService wbParser,
        OzonParserService ozonParser,
        ReviewAnalysisService reviewService,
        OpenRouterService aiService,
        ILogger<MarketAnalysisService> logger)
    {
        _searchService = searchService;
        _wbParser = wbParser;
        _ozonParser = ozonParser;
        _reviewService = reviewService;
        _aiService = aiService;
        _logger = logger;
    }

    public async Task<MarketAnalysis> AnalyzeMarketAsync(string searchQuery, int maxProductsPerPlatform = 10)
    {
        _logger.LogInformation("Начинаю анализ рынка для запроса: {Query}", searchQuery);
        
        var analysis = new MarketAnalysis
        {
            SearchQuery = searchQuery
        };

        IWebDriver driver = null;
        try
        {
            // Создаем единый драйвер для всех операций
            var options = new ChromeOptions();
            // options.AddArgument("--headless"); // Отключено для отладки
            options.AddArgument("--disable-gpu");
            options.AddArgument("--no-sandbox");
            options.AddArgument("--window-size=1200,800");
            options.AddArgument("--disable-blink-features=AutomationControlled");
            options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

            driver = new ChromeDriver(options);
            _logger.LogInformation("Браузер создан и готов к работе");

            // 1. Поиск товаров на Wildberries
            _logger.LogInformation("Ищу товары на Wildberries...");
            var wildberriesProducts = await _searchService.SearchWildberriesProductsAsync(driver, searchQuery, maxProductsPerPlatform);
            
            // 2. Поиск товаров на Ozon
            _logger.LogInformation("Ищу товары на Ozon...");
            var ozonProducts = await _searchService.SearchOzonProductsAsync(driver, searchQuery, maxProductsPerPlatform);

            // 3. Парсинг данных товаров с Wildberries
            _logger.LogInformation("Парсинг данных товаров с Wildberries...");
            foreach (var url in wildberriesProducts.Take(3))
            {
                try
                {
                    _logger.LogInformation("Парсинг товара Wildberries: {Url}", url);
                    var productData = await _wbParser.ParseProductAsync(driver, url);
                    if (!string.IsNullOrEmpty(productData.Title))
                    {
                        analysis.Products.Add(productData);
                        _logger.LogInformation("Товар Wildberries добавлен: {Title}", productData.Title);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при парсинге товара Wildberries: {Url}", url);
                }
            }

            // 4. Парсинг данных товаров с Ozon
            _logger.LogInformation("Парсинг данных товаров с Ozon...");
            foreach (var url in ozonProducts.Take(3))
            {
                try
                {
                    _logger.LogInformation("Парсинг товара Ozon: {Url}", url);
                    var productData = await _ozonParser.ParseProductAsync(driver, url);
                    if (!string.IsNullOrEmpty(productData.Title))
                    {
                        analysis.Products.Add(productData);
                        _logger.LogInformation("Товар Ozon добавлен: {Title}", productData.Title);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при парсинге товара Ozon: {Url}", url);
                }
            }

            // 5. Получаем отзывы для первых товаров
            foreach (var product in analysis.Products.Take(2))
            {
                try
                {
                    _logger.LogInformation("Получение отзывов для товара: {Title}", product.Title);
                    ProductReviews reviews;
                    
                    if (product.Url != null && product.Url.Contains("wildberries.ru"))
                    {
                        reviews = await _reviewService.GetWildberriesReviewsAsync(driver, product.Url, 5);
                    }
                    else if (product.Url != null && product.Url.Contains("ozon.ru"))
                    {
                        reviews = await _reviewService.GetOzonReviewsAsync(driver, product.Url, 5);
                    }
                    else
                    {
                        continue;
                    }

                    if (reviews.Reviews.Any())
                    {
                        analysis.Reviews.Add(reviews);
                        _logger.LogInformation("Отзывы добавлены для товара: {Title}, количество: {Count}", 
                            product.Title, reviews.Reviews.Count);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка при получении отзывов для товара: {Title}", product.Title);
                }
            }

            // 6. Анализ цен
            analysis.PriceAnalysis = AnalyzePrices(analysis.Products);

            // 7. Анализ отзывов
            analysis.ReviewAnalysis = AnalyzeReviews(analysis.Reviews);

            // 8. AI-анализ всего массива данных
            _logger.LogInformation("Отправляю данные на AI-анализ...");
            var aiAnalysis = await _aiService.AnalyzeMarketAsync(analysis);
            
            // Обновляем анализ результатами AI
            analysis.Strengths = aiAnalysis.Strengths;
            analysis.Weaknesses = aiAnalysis.Weaknesses;
            analysis.Opportunities = aiAnalysis.Opportunities;
            analysis.Recommendations = aiAnalysis.Recommendations;
            analysis.MarketForecast = aiAnalysis.MarketForecast;
            analysis.RawResponse = aiAnalysis.RawResponse;

            _logger.LogInformation("Анализ рынка завершен. Обработано товаров: {Count}", analysis.Products.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при анализе рынка");
        }
        finally
        {
            // Закрываем браузер
            try
            {
                driver?.Quit();
                driver?.Dispose();
                _logger.LogInformation("Браузер закрыт");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ошибка при закрытии браузера");
            }
        }

        return analysis;
    }

    private PriceAnalysis AnalyzePrices(List<ProductData> products)
    {
        var analysis = new PriceAnalysis();
        var allPrices = new List<double>();

        // Анализ цен Wildberries
        var wbPrices = products
            .Where(p => p.Url.Contains("wildberries.ru"))
            .Select(p => ExtractPrice(p.Price))
            .Where(p => p > 0)
            .ToList();
        
        if (wbPrices.Any())
        {
            analysis.WildberriesAveragePrice = wbPrices.Average();
            allPrices.AddRange(wbPrices);
        }

        // Анализ цен Ozon
        var ozonPrices = products
            .Where(p => p.Url.Contains("ozon.ru"))
            .Select(p => ExtractPrice(p.Price))
            .Where(p => p > 0)
            .ToList();
        
        if (ozonPrices.Any())
        {
            analysis.OzonAveragePrice = ozonPrices.Average();
            allPrices.AddRange(ozonPrices);
        }

        // Общая статистика
        if (allPrices.Any())
        {
            analysis.OverallAveragePrice = allPrices.Average();
            analysis.MinPrice = allPrices.Min();
            analysis.MaxPrice = allPrices.Max();

            // Сегментация цен
            var sortedPrices = allPrices.OrderBy(p => p).ToList();
            var count = sortedPrices.Count;
            
            if (count >= 3)
            {
                analysis.PriceSegments.Add($"Бюджетный сегмент: до {sortedPrices[count / 3]:F0}₽");
                analysis.PriceSegments.Add($"Средний сегмент: {sortedPrices[count / 3]:F0}₽ - {sortedPrices[count * 2 / 3]:F0}₽");
                analysis.PriceSegments.Add($"Премиум сегмент: от {sortedPrices[count * 2 / 3]:F0}₽");
            }
        }

        return analysis;
    }

    private ReviewAnalysis AnalyzeReviews(List<ProductReviews> reviews)
    {
        var analysis = new ReviewAnalysis();
        var allReviewTexts = new List<string>();
        var allRatings = new List<int>();

        foreach (var productReviews in reviews)
        {
            allRatings.AddRange(productReviews.Reviews.Select(r => r.Rating));
            allReviewTexts.AddRange(productReviews.Reviews.Select(r => r.Text));
        }

        // Средний рейтинг
        if (allRatings.Any())
        {
            analysis.AverageRating = allRatings.Average();
        }

        analysis.TotalReviews = allReviewTexts.Count;

        // Анализ ключевых слов (упрощенная версия)
        var positiveKeywords = new[] { "отличный", "хороший", "качественный", "удобный", "стильный", "красивый", "доволен", "рекомендую" };
        var negativeKeywords = new[] { "плохой", "некачественный", "дешевый", "ломается", "неудобный", "разочарован", "не рекомендую" };

        foreach (var keyword in positiveKeywords)
        {
            var count = allReviewTexts.Count(text => text.ToLower().Contains(keyword));
            if (count > 0)
            {
                analysis.CommonPositiveKeywords.Add($"{keyword}: {count} раз");
            }
        }

        foreach (var keyword in negativeKeywords)
        {
            var count = allReviewTexts.Count(text => text.ToLower().Contains(keyword));
            if (count > 0)
            {
                analysis.CommonNegativeKeywords.Add($"{keyword}: {count} раз");
            }
        }

        return analysis;
    }

    private double ExtractPrice(string priceText)
    {
        if (string.IsNullOrEmpty(priceText))
            return 0;

        // Извлекаем числа из строки цены
        var numbers = System.Text.RegularExpressions.Regex.Matches(priceText, @"\d+");
        if (numbers.Count > 0)
        {
            var priceString = string.Join("", numbers.Select(m => m.Value));
            if (double.TryParse(priceString, out double price))
            {
                return price;
            }
        }

        return 0;
    }
} 