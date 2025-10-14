using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using WBCardGuru.Bot.Models;

namespace WBCardGuru.Bot.Services;

public class WildberriesParserService
{
    private readonly WebDriverWait _wait;
    private readonly ILogger<WildberriesParserService> _logger;

    public WildberriesParserService(ILogger<WildberriesParserService> logger)
    {
        _logger = logger;
        var options = new ChromeOptions();
        // options.AddArgument("--headless");
        options.AddArgument("--disable-gpu");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--window-size=800,600");
        options.AddArgument("--disable-blink-features=AutomationControlled");
        options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");

        var driver = new ChromeDriver(options);
        _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
    }

    public async Task<ProductData> ParseProductAsync(IWebDriver driver, string url)
    {
        try
        {
            _logger.LogInformation("Начинаю парсинг товара Wildberries по URL: {Url}", url);
            driver.Navigate().GoToUrl(url);
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
            wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState").Equals("complete"));
            _logger.LogInformation("Страница Wildberries загружена");
            await Task.Delay(5000);
            if (!driver.Url.Contains("wildberries.ru"))
            {
                throw new Exception("Не удалось загрузить страницу Wildberries");
            }
            var productData = new ProductData { Url = url };
            try
            {
                _wait.Until(d => d.FindElement(By.CssSelector("h1")));
                var titleElement = driver.FindElement(By.CssSelector("h1"));
                productData.Title = titleElement.Text.Trim();
                _logger.LogInformation("Заголовок найден: {Title}", productData.Title);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти заголовок");
            }

            try
            {
                // Пробуем разные селекторы для описания
                var descriptionSelectors = new[]
                {
                    ".product-page__description",
                    ".collapsible__content",
                    ".product-page__description-text",
                    "[data-link*='description']"
                };

                foreach (var selector in descriptionSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.Description = element.Text.Trim();
                            _logger.LogInformation("Описание найдено через селектор: {Selector}", selector);
                            break;
                        }
                    }
                    catch
                    {
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти описание");
            }

            try
            {
                // Пробуем разные селекторы для цены
                var priceSelectors = new[]
                {
                    ".price-block__price",
                    ".price-block__final-price",
                    "[data-link*='price']",
                    ".price-block__price-wrapper"
                };

                foreach (var selector in priceSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.Price = element.Text.Trim();
                            _logger.LogInformation("Цена найдена через селектор: {Selector}", selector);
                            break;
                        }
                    }
                    catch
                    {
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти цену");
            }

            try
            {
                // Пробуем разные селекторы для рейтинга
                var ratingSelectors = new[]
                {
                    ".product-page__rating",
                    ".rating",
                    "[data-link*='rating']"
                };

                foreach (var selector in ratingSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.Rating = element.Text.Trim();
                            _logger.LogInformation("Рейтинг найден через селектор: {Selector}", selector);
                            break;
                        }
                    }
                    catch
                    {
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти рейтинг");
            }

            try
            {
                // Пробуем разные селекторы для количества отзывов
                var reviewsSelectors = new[]
                {
                    ".product-page__reviews-count",
                    ".rating__count",
                    "[data-link*='reviews']"
                };

                foreach (var selector in reviewsSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.ReviewsCount = element.Text.Trim();
                            _logger.LogInformation("Количество отзывов найдено через селектор: {Selector}", selector);
                            break;
                        }
                    }
                    catch
                    {
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти количество отзывов");
            }

            // Проверяем, что получили хотя бы какие-то данные
            if (string.IsNullOrEmpty(productData.Title) && 
                string.IsNullOrEmpty(productData.Description) && 
                string.IsNullOrEmpty(productData.Price))
            {
                throw new Exception("Не удалось получить данные о товаре");
            }

            productData.Images = GetImages(driver);
            productData.Characteristics = GetCharacteristics(driver);

            _logger.LogInformation("Парсинг завершен успешно");
            return productData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при парсинге товара");
            throw new Exception($"Не удалось получить данные о товаре: {ex.Message}");
        }
    }

    private List<string> GetImages(IWebDriver driver)
    {
        var images = new List<string>();
        try
        {
            var imageSelectors = new[]
            {
                ".product-page__image img",
                ".swiper-slide img",
                "[data-link*='image'] img"
            };

            foreach (var selector in imageSelectors)
            {
                try
                {
                    var imageElements = driver.FindElements(By.CssSelector(selector));
                    if (imageElements.Count > 0)
                    {
                        _logger.LogInformation("Найдено изображений через селектор {Selector}: {Count}", selector, imageElements.Count);
                        foreach (var img in imageElements)
                        {
                            var src = img.GetAttribute("src");
                            if (!string.IsNullOrEmpty(src))
                            {
                                images.Add(src);
                            }
                        }
                        if (images.Count > 0) break;
                    }
                }
                catch
                {
                    continue;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось получить изображения товара");
        }
        return images;
    }

    private Dictionary<string, string> GetCharacteristics(IWebDriver driver)
    {
        var characteristics = new Dictionary<string, string>();
        try
        {
            var characteristicSelectors = new[]
            {
                ".product-params__row",
                ".product-params__item",
                "[data-link*='characteristics'] tr"
            };

            foreach (var selector in characteristicSelectors)
            {
                try
                {
                    var rows = driver.FindElements(By.CssSelector(selector));
                    if (rows.Count > 0)
                    {
                        _logger.LogInformation("Найдено характеристик через селектор {Selector}: {Count}", selector, rows.Count);
                        foreach (var row in rows)
                        {
                            try
                            {
                                var name = row.FindElement(By.CssSelector(".product-params__label, td:first-child")).Text.Trim();
                                var value = row.FindElement(By.CssSelector(".product-params__value, td:last-child")).Text.Trim();
                                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(value))
                                {
                                    characteristics[name] = value;
                                }
                            }
                            catch
                            {
                                continue;
                            }
                        }
                        if (characteristics.Count > 0) break;
                    }
                }
                catch
                {
                    continue;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Не удалось получить характеристики товара");
        }
        return characteristics;
    }
} 