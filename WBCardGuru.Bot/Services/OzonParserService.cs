using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using WBCardGuru.Bot.Models;

namespace WBCardGuru.Bot.Services;

public class OzonParserService
{
    private readonly ILogger<OzonParserService> _logger;

    public OzonParserService(ILogger<OzonParserService> logger)
    {
        _logger = logger;
    }

    public async Task<ProductData> ParseProductAsync(IWebDriver driver, string url)
    {
        try
        {
            _logger.LogInformation("Начинаю парсинг товара Ozon по URL: {Url}", url);
            driver.Navigate().GoToUrl(url);
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
            wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState").Equals("complete"));
            _logger.LogInformation("Страница Ozon загружена");
            await Task.Delay(5000);
            if (!driver.Url.Contains("ozon.ru"))
            {
                throw new Exception("Не удалось загрузить страницу Ozon");
            }
            var productData = new ProductData { Url = url };
            try
            {
                wait.Until(d => d.FindElement(By.CssSelector("h1")));
                var titleElement = driver.FindElement(By.CssSelector("h1"));
                productData.Title = titleElement.Text.Trim();
                _logger.LogInformation("Заголовок Ozon найден: {Title}", productData.Title);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти заголовок Ozon");
            }
            try
            {
                var descriptionSelectors = new[]
                {
                    ".product-page__description",
                    ".product-description",
                    "[data-widget='webProductDescription']",
                    ".description"
                };
                foreach (var selector in descriptionSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.Description = element.Text.Trim();
                            _logger.LogInformation("Описание Ozon найдено через селектор: {Selector}", selector);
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
                _logger.LogWarning(ex, "Не удалось найти описание Ozon");
            }
            try
            {
                var priceSelectors = new[]
                {
                    ".price-block__price",
                    ".price",
                    "[data-widget='webPrice']",
                    ".product-price"
                };
                foreach (var selector in priceSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.Price = element.Text.Trim();
                            _logger.LogInformation("Цена Ozon найдена через селектор: {Selector}", selector);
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
                _logger.LogWarning(ex, "Не удалось найти цену Ozon");
            }
            try
            {
                var ratingSelectors = new[]
                {
                    ".rating",
                    "[data-widget='webReviewSummary']",
                    ".product-rating"
                };
                foreach (var selector in ratingSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.Rating = element.Text.Trim();
                            _logger.LogInformation("Рейтинг Ozon найден через селектор: {Selector}", selector);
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
                _logger.LogWarning(ex, "Не удалось найти рейтинг Ozon");
            }
            try
            {
                var reviewsSelectors = new[]
                {
                    ".reviews-count",
                    "[data-widget='webReviewSummary']",
                    ".rating-count"
                };
                foreach (var selector in reviewsSelectors)
                {
                    try
                    {
                        var element = driver.FindElement(By.CssSelector(selector));
                        if (!string.IsNullOrEmpty(element.Text.Trim()))
                        {
                            productData.ReviewsCount = element.Text.Trim();
                            _logger.LogInformation("Количество отзывов Ozon найдено через селектор: {Selector}", selector);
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
                _logger.LogWarning(ex, "Не удалось найти количество отзывов Ozon");
            }
            if (string.IsNullOrEmpty(productData.Title))
            {
                _logger.LogWarning("Не удалось получить данные товара Ozon");
            }
            _logger.LogInformation("Парсинг товара Ozon завершен: {Title}", productData.Title);
            return productData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при парсинге товара Ozon");
        }
        return new ProductData();
    }
} 