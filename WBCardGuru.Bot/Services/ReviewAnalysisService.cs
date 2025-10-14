using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using WBCardGuru.Bot.Models;

namespace WBCardGuru.Bot.Services;

public class ReviewAnalysisService
{
    private readonly ILogger<ReviewAnalysisService> _logger;

    public ReviewAnalysisService(ILogger<ReviewAnalysisService> logger)
    {
        _logger = logger;
    }

    public async Task<ProductReviews> GetWildberriesReviewsAsync(IWebDriver driver, string productUrl, int maxReviews = 20)
    {
        var reviews = new ProductReviews
        {
            ProductUrl = productUrl,
            Platform = "Wildberries"
        };

        try
        {
            _logger.LogInformation("Получаю отзывы с Wildberries: {Url}", productUrl);
            
            driver.Navigate().GoToUrl(productUrl);
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
            wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState").Equals("complete"));
            await Task.Delay(3000);

            // Получаем название товара
            try
            {
                var titleElement = driver.FindElement(By.CssSelector("h1"));
                reviews.ProductTitle = titleElement.Text.Trim();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось получить название товара");
            }

            // Получаем средний рейтинг
            try
            {
                var ratingElement = driver.FindElement(By.CssSelector(".product-page__rating"));
                var ratingText = ratingElement.Text.Trim();
                if (double.TryParse(ratingText.Replace(',', '.'), out double rating))
                {
                    reviews.AverageRating = rating;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось получить средний рейтинг");
            }

            // Ищем ссылку на отзывы и переходим на страницу отзывов
            try
            {
                var reviewsLink = driver.FindElement(By.CssSelector("a[href*='reviews']"));
                var reviewsUrl = reviewsLink.GetAttribute("href");
                
                if (!string.IsNullOrEmpty(reviewsUrl))
                {
                    driver.Navigate().GoToUrl(reviewsUrl);
                    wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState").Equals("complete"));
                    await Task.Delay(3000);

                    // Парсим отзывы
                    var reviewElements = driver.FindElements(By.CssSelector(".review-item"));
                    
                    foreach (var reviewElement in reviewElements.Take(maxReviews))
                    {
                        try
                        {
                            var review = new ReviewData { Platform = "Wildberries" };

                            // Рейтинг
                            try
                            {
                                var ratingElement = reviewElement.FindElement(By.CssSelector(".rating"));
                                var ratingText = ratingElement.GetAttribute("data-rating");
                                if (int.TryParse(ratingText, out int rating))
                                {
                                    review.Rating = rating;
                                }
                            }
                            catch { }

                            // Текст отзыва
                            try
                            {
                                var textElement = reviewElement.FindElement(By.CssSelector(".review-text"));
                                review.Text = textElement.Text.Trim();
                            }
                            catch { }

                            // Автор
                            try
                            {
                                var authorElement = reviewElement.FindElement(By.CssSelector(".review-author"));
                                review.Author = authorElement.Text.Trim();
                            }
                            catch { }

                            // Дата
                            try
                            {
                                var dateElement = reviewElement.FindElement(By.CssSelector(".review-date"));
                                var dateText = dateElement.Text.Trim();
                                if (DateTime.TryParse(dateText, out DateTime date))
                                {
                                    review.Date = date;
                                }
                            }
                            catch { }

                            if (!string.IsNullOrEmpty(review.Text))
                            {
                                reviews.Reviews.Add(review);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Ошибка при парсинге отзыва");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось перейти на страницу отзывов");
            }

            reviews.TotalReviews = reviews.Reviews.Count;
            _logger.LogInformation("Получено отзывов с Wildberries: {Count}", reviews.TotalReviews);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении отзывов с Wildberries");
        }

        return reviews;
    }

    public async Task<ProductReviews> GetOzonReviewsAsync(IWebDriver driver, string productUrl, int maxReviews = 20)
    {
        var reviews = new ProductReviews
        {
            ProductUrl = productUrl,
            Platform = "Ozon"
        };

        try
        {
            _logger.LogInformation("Получаю отзывы с Ozon: {Url}", productUrl);
            
            driver.Navigate().GoToUrl(productUrl);
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(30));
            wait.Until(d => ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState").Equals("complete"));
            await Task.Delay(3000);

            // Получаем название товара
            try
            {
                var titleElement = driver.FindElement(By.CssSelector("h1"));
                reviews.ProductTitle = titleElement.Text.Trim();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось получить название товара Ozon");
            }

            // Получаем средний рейтинг
            try
            {
                var ratingElement = driver.FindElement(By.CssSelector("[data-widget='webReviewSummary']"));
                var ratingText = ratingElement.Text.Trim();
                // Извлекаем рейтинг из текста (например, "4.5 из 5")
                var ratingMatch = System.Text.RegularExpressions.Regex.Match(ratingText, @"(\d+[.,]\d+)");
                if (ratingMatch.Success && double.TryParse(ratingMatch.Groups[1].Value.Replace(',', '.'), out double rating))
                {
                    reviews.AverageRating = rating;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось получить средний рейтинг Ozon");
            }

            // Ищем отзывы на странице товара
            try
            {
                var reviewElements = driver.FindElements(By.CssSelector("[data-widget='webReview']"));
                
                foreach (var reviewElement in reviewElements.Take(maxReviews))
                {
                    try
                    {
                        var review = new ReviewData { Platform = "Ozon" };

                        // Рейтинг
                        try
                        {
                            var ratingElement = reviewElement.FindElement(By.CssSelector(".rating"));
                            var ratingText = ratingElement.GetAttribute("data-rating");
                            if (int.TryParse(ratingText, out int rating))
                            {
                                review.Rating = rating;
                            }
                        }
                        catch { }

                        // Текст отзыва
                        try
                        {
                            var textElement = reviewElement.FindElement(By.CssSelector(".review-text"));
                            review.Text = textElement.Text.Trim();
                        }
                        catch { }

                        // Автор
                        try
                        {
                            var authorElement = reviewElement.FindElement(By.CssSelector(".review-author"));
                            review.Author = authorElement.Text.Trim();
                        }
                        catch { }

                        // Дата
                        try
                        {
                            var dateElement = reviewElement.FindElement(By.CssSelector(".review-date"));
                            var dateText = dateElement.Text.Trim();
                            if (DateTime.TryParse(dateText, out DateTime date))
                            {
                                review.Date = date;
                            }
                        }
                        catch { }

                        if (!string.IsNullOrEmpty(review.Text))
                        {
                            reviews.Reviews.Add(review);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Ошибка при парсинге отзыва Ozon");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Не удалось найти отзывы на странице Ozon");
            }

            reviews.TotalReviews = reviews.Reviews.Count;
            _logger.LogInformation("Получено отзывов с Ozon: {Count}", reviews.TotalReviews);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении отзывов с Ozon");
        }

        return reviews;
    }
} 