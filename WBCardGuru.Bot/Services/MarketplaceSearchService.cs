using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using WBCardGuru.Bot.Models;

namespace WBCardGuru.Bot.Services;

public class MarketplaceSearchService
{
    private readonly ILogger<MarketplaceSearchService> _logger;

    public MarketplaceSearchService(ILogger<MarketplaceSearchService> logger)
    {
        _logger = logger;
    }

    public async Task<List<string>> SearchWildberriesProductsAsync(IWebDriver driver, string searchQuery, int maxProducts = 15)
    {
        var productUrls = new List<string>();
        try
        {
            _logger.LogInformation("Начинаю поиск товаров на Wildberries: {Query}", searchQuery);
            var searchUrl = $"https://www.wildberries.ru/catalog/0/search.aspx?search={Uri.EscapeDataString(searchQuery)}";
            _logger.LogInformation("Переход по URL: {Url}", searchUrl);
            driver.Navigate().GoToUrl(searchUrl);
            await Task.Delay(5000);
            _logger.LogInformation("Текущий URL: {Url}", driver.Url);
            var selectors = new[]
            {
                ".product-card",
                ".product-card__link",
                "[data-card-type='product']",
                ".card-product",
                ".product-item",
                ".search-result-item"
            };
            var productCards = new List<OpenQA.Selenium.IWebElement>();
            foreach (var selector in selectors)
            {
                try
                {
                    var elements = driver.FindElements(OpenQA.Selenium.By.CssSelector(selector));
                    _logger.LogInformation("Селектор '{Selector}' нашел {Count} элементов", selector, elements.Count);
                    if (elements.Count > 0)
                    {
                        productCards = elements.ToList();
                        _logger.LogInformation("Используем селектор: {Selector}", selector);
                        break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Ошибка с селектором: {Selector}", selector);
                }
            }
            _logger.LogInformation("Итого найдено карточек товаров: {Count}", productCards.Count);
            if (productCards.Count == 0)
            {
                _logger.LogInformation("Карточки не найдены, ищем любые ссылки на товары...");
                var allLinks = driver.FindElements(OpenQA.Selenium.By.CssSelector("a[href*='/catalog/']"));
                _logger.LogInformation("Найдено ссылок на товары: {Count}", allLinks.Count);
                foreach (var link in allLinks.Take(maxProducts))
                {
                    try
                    {
                        var productUrl = link.GetAttribute("href");
                        if (!string.IsNullOrEmpty(productUrl) && productUrl.Contains("/catalog/"))
                        {
                            productUrls.Add(productUrl);
                            _logger.LogInformation("Добавлена ссылка: {Url}", productUrl);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Не удалось извлечь ссылку");
                    }
                }
            }
            else
            {
                foreach (var card in productCards.Take(maxProducts))
                {
                    try
                    {
                        var linkSelectors = new[]
                        {
                            "a.product-card__link",
                            "a[href*='/catalog/']",
                            "a",
                            ".product-card__link"
                        };
                        OpenQA.Selenium.IWebElement? linkElement = null;
                        foreach (var linkSelector in linkSelectors)
                        {
                            try
                            {
                                linkElement = card.FindElement(OpenQA.Selenium.By.CssSelector(linkSelector));
                                if (linkElement != null) break;
                            }
                            catch { }
                        }
                        if (linkElement != null)
                        {
                            var productUrl = linkElement.GetAttribute("href");
                            if (!string.IsNullOrEmpty(productUrl) && productUrl.Contains("/catalog/"))
                            {
                                productUrls.Add(productUrl);
                                _logger.LogInformation("Добавлена ссылка: {Url}", productUrl);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Не удалось извлечь ссылку из карточки товара");
                    }
                }
            }
            _logger.LogInformation("Успешно собрано ссылок: {Count}", productUrls.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при поиске товаров на Wildberries");
        }
        return productUrls;
    }

    public async Task<List<string>> SearchOzonProductsAsync(IWebDriver driver, string searchQuery, int maxProducts = 15)
    {
        var productUrls = new List<string>();
        try
        {
            _logger.LogInformation("Начинаю поиск товаров на Ozon: {Query}", searchQuery);
            var searchUrl = $"https://www.ozon.ru/search/?text={Uri.EscapeDataString(searchQuery)}";
            _logger.LogInformation("Переход по URL Ozon: {Url}", searchUrl);
            driver.Navigate().GoToUrl(searchUrl);
            await Task.Delay(5000);
            _logger.LogInformation("Текущий URL Ozon: {Url}", driver.Url);
            var selectors = new[]
            {
                "[data-widget='searchResultsV2Item']",
                ".tile-hover-target",
                ".product-card",
                "[data-widget='searchResultsItem']",
                ".search-result-item",
                ".product-item"
            };
            var productCards = new List<OpenQA.Selenium.IWebElement>();
            foreach (var selector in selectors)
            {
                try
                {
                    var elements = driver.FindElements(OpenQA.Selenium.By.CssSelector(selector));
                    _logger.LogInformation("Селектор Ozon '{Selector}' нашел {Count} элементов", selector, elements.Count);
                    if (elements.Count > 0)
                    {
                        productCards = elements.ToList();
                        _logger.LogInformation("Используем селектор Ozon: {Selector}", selector);
                        break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Ошибка с селектором Ozon: {Selector}", selector);
                }
            }
            _logger.LogInformation("Итого найдено карточек товаров на Ozon: {Count}", productCards.Count);
            if (productCards.Count == 0)
            {
                _logger.LogInformation("Карточки Ozon не найдены, ищем любые ссылки на товары...");
                var allLinks = driver.FindElements(OpenQA.Selenium.By.CssSelector("a[href*='/product/']"));
                _logger.LogInformation("Найдено ссылок на товары Ozon: {Count}", allLinks.Count);
                foreach (var link in allLinks.Take(maxProducts))
                {
                    try
                    {
                        var productUrl = link.GetAttribute("href");
                        if (!string.IsNullOrEmpty(productUrl) && productUrl.Contains("/product/"))
                        {
                            if (productUrl.StartsWith("/"))
                            {
                                productUrl = "https://www.ozon.ru" + productUrl;
                            }
                            productUrls.Add(productUrl);
                            _logger.LogInformation("Добавлена ссылка Ozon: {Url}", productUrl);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Не удалось извлечь ссылку Ozon");
                    }
                }
            }
            else
            {
                foreach (var card in productCards.Take(maxProducts))
                {
                    try
                    {
                        var linkSelectors = new[]
                        {
                            "a[href*='/product/']",
                            "a.tile-hover-target",
                            "a",
                            ".tile-hover-target"
                        };
                        OpenQA.Selenium.IWebElement? linkElement = null;
                        foreach (var linkSelector in linkSelectors)
                        {
                            try
                            {
                                linkElement = card.FindElement(OpenQA.Selenium.By.CssSelector(linkSelector));
                                if (linkElement != null) break;
                            }
                            catch { }
                        }
                        if (linkElement != null)
                        {
                            var productUrl = linkElement.GetAttribute("href");
                            if (!string.IsNullOrEmpty(productUrl) && productUrl.Contains("/product/"))
                            {
                                if (productUrl.StartsWith("/"))
                                {
                                    productUrl = "https://www.ozon.ru" + productUrl;
                                }
                                productUrls.Add(productUrl);
                                _logger.LogInformation("Добавлена ссылка Ozon: {Url}", productUrl);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Не удалось извлечь ссылку из карточки товара Ozon");
                    }
                }
            }
            _logger.LogInformation("Успешно собрано ссылок Ozon: {Count}", productUrls.Count);
            _logger.LogInformation($"Найдено товаров Ozon: {productUrls.Count}");
            foreach (var url in productUrls)
            {
                _logger.LogInformation($"Ozon товар: {url}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при поиске товаров на Ozon");
        }
        return productUrls;
    }
} 