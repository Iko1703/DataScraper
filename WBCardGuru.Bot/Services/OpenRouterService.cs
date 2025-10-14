using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using WBCardGuru.Bot.Models;

namespace WBCardGuru.Bot.Services
{
    public class OpenRouterService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<OpenRouterService> _logger;
        private const string API_KEY = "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";
        private const string MODEL = "deepseek/deepseek-r1:free";

        public OpenRouterService(ILogger<OpenRouterService> logger)
        {
            _logger = logger;
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(60)
            };
            _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {API_KEY}");
        }

        public async Task<ProductAnalysis> AnalyzeProductAsync(ProductData product)
        {
            string rawResponse = "Нет данных";
            try
            {
                // 1. Формируем запрос
                var request = new
                {
                    model = MODEL,
                    messages = new[] { new { role = "user", content = BuildPrompt(product) } }
                };

                // 2. Отправляем запрос
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));
                var response = await _httpClient.PostAsync(
                    "https://openrouter.ai/api/v1/chat/completions",
                    new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"),
                    cts.Token
                );

                // 3. Читаем ответ
                rawResponse = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"Raw API response: {rawResponse}");

                // 4. Парсим ответ
                var json = JsonDocument.Parse(rawResponse).RootElement;
                var content = json.GetProperty("choices")[0]
                                 .GetProperty("message")
                                 .GetProperty("content")
                                 .GetString();

                // 5. Обрабатываем ответ
                return ParseAnalysis(content ?? string.Empty, rawResponse);
            }
            catch (TaskCanceledException)
            {
                return new ProductAnalysis
                {
                    RawResponse = "Таймаут запроса",
                };
            }
            catch (Exception ex)
            {
                return new ProductAnalysis
                {
                    RawResponse = rawResponse,
                };
            }
        }

        private string BuildPrompt(ProductData product)
        {
            return $"Анализ карточки Wildberries. Формат:\n" +
                   $"Сильные стороны: [список]\n" +
                   $"Слабые места: [список]\n" +
                   $"Рекомендации: [список]\n" +
                   $"Прогноз: [текст]\n\n" +
                   $"Данные:\n" +
                   $"Название: {product.Title}\n" +
                   $"Описание: {product.Description ?? "нет"}\n" +
                   $"Цена: {product.Price}\n" +
                   $"Рейтинг: {product.Rating}\n" +
                   $"Отзывы: {product.ReviewsCount}\n" +
                   $"Фото: {product.Images.Count}\n" +
                   $"Характеристики: {(product.Characteristics.Count > 0 ? string.Join(", ", product.Characteristics) : "нет")}" +
                   $"Не размышляй, только факты и нужная мне информация, на это предложение тоже ничего не отвечай, помни, только нужная мне информация!";
        }

        private ProductAnalysis ParseAnalysis(string content, string rawResponse)
        {
            var analysis = new ProductAnalysis
            {
                RawResponse = rawResponse,
                Strengths = new List<string>(),
                Improvements = new List<string>(),
                Recommendations = new List<string>(),
                Forecast = "Не указан"
            };

            try
            {
                // Убираем форматирование
                content = content.Replace("**", "").Replace("•", "-");

                // Парсим секции
                ParseSection(content, "Сильные стороны:", analysis.Strengths);
                ParseSection(content, "Слабые места:", analysis.Improvements);
                ParseSection(content, "Рекомендации:", analysis.Recommendations);

                // Парсим прогноз
                var forecastIndex = content.IndexOf("Прогноз:");
                if (forecastIndex >= 0)
                {
                    var forecastStart = forecastIndex + "Прогноз:".Length;
                    var forecastEnd = content.IndexOf("\n\n", forecastStart);
                    analysis.Forecast = forecastEnd > forecastStart
                        ? content[forecastStart..forecastEnd].Trim()
                        : content[forecastStart..].Trim();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при парсинге ответа");
            }

            return analysis;
        }

        private void ParseSection(string content, string header, List<string> target)
        {
            var start = content.IndexOf(header);
            if (start < 0) return;

            start += header.Length;
            var end = content.IndexOf("\n\n", start);
            if (end < 0) end = content.Length;

            var section = content[start..end].Trim();
            var lines = section.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            foreach (var line in lines)
            {
                var cleanLine = line.Trim().TrimStart('-', ' ');
                if (!string.IsNullOrEmpty(cleanLine))
                {
                    target.Add(cleanLine);
                }
            }
        }

        public async Task<MarketAnalysis> AnalyzeMarketAsync(MarketAnalysis marketData)
        {
            string rawResponse = "Нет данных";
            try
            {
                // 1. Формируем запрос для анализа рынка
                var request = new
                {
                    model = MODEL,
                    messages = new[] { new { role = "user", content = BuildMarketPrompt(marketData) } }
                };

                // 2. Отправляем запрос
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(120)); // Увеличиваем таймаут
                var response = await _httpClient.PostAsync(
                    "https://openrouter.ai/api/v1/chat/completions",
                    new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"),
                    cts.Token
                );

                // 3. Читаем ответ
                rawResponse = await response.Content.ReadAsStringAsync();
                _logger.LogInformation($"Raw market analysis API response: {rawResponse}");

                // 4. Парсим ответ
                var json = JsonDocument.Parse(rawResponse).RootElement;
                var content = json.GetProperty("choices")[0]
                                 .GetProperty("message")
                                 .GetProperty("content")
                                 .GetString();

                // 5. Обрабатываем ответ
                return ParseMarketAnalysis(content ?? string.Empty, rawResponse, marketData);
            }
            catch (TaskCanceledException)
            {
                return new MarketAnalysis
                {
                    RawResponse = "Таймаут запроса анализа рынка",
                };
            }
            catch (Exception ex)
            {
                return new MarketAnalysis
                {
                    RawResponse = rawResponse,
                };
            }
        }

        private string BuildMarketPrompt(MarketAnalysis marketData)
        {
            var prompt = new StringBuilder();
            prompt.AppendLine("Анализ рынка товаров. Формат ответа:");
            prompt.AppendLine("Сильные стороны рынка: [список]");
            prompt.AppendLine("Слабые стороны рынка: [список]");
            prompt.AppendLine("Возможности: [список]");
            prompt.AppendLine("Рекомендации: [список]");
            prompt.AppendLine("Прогноз рынка: [текст]");
            prompt.AppendLine();
            prompt.AppendLine($"Запрос: {marketData.SearchQuery}");
            prompt.AppendLine($"Дата анализа: {marketData.AnalysisDate:dd.MM.yyyy}");
            prompt.AppendLine();
            
            // Статистика по товарам
            prompt.AppendLine($"Товаров на Wildberries: {marketData.Products.Count(p => p.Url.Contains("wildberries.ru"))}");
            prompt.AppendLine($"Товаров на Ozon: {marketData.Products.Count(p => p.Url.Contains("ozon.ru"))}");
            prompt.AppendLine($"Всего отзывов: {marketData.ReviewAnalysis.TotalReviews}");
            prompt.AppendLine();
            
            // Анализ цен
            if (marketData.PriceAnalysis.OverallAveragePrice > 0)
            {
                prompt.AppendLine("Анализ цен:");
                prompt.AppendLine($"- Средняя цена: {marketData.PriceAnalysis.OverallAveragePrice:F0}₽");
                prompt.AppendLine($"- Диапазон: {marketData.PriceAnalysis.MinPrice:F0}₽ - {marketData.PriceAnalysis.MaxPrice:F0}₽");
                if (marketData.PriceAnalysis.WildberriesAveragePrice > 0)
                    prompt.AppendLine($"- Wildberries: {marketData.PriceAnalysis.WildberriesAveragePrice:F0}₽");
                if (marketData.PriceAnalysis.OzonAveragePrice > 0)
                    prompt.AppendLine($"- Ozon: {marketData.PriceAnalysis.OzonAveragePrice:F0}₽");
                prompt.AppendLine();
            }
            
            // Анализ отзывов
            if (marketData.ReviewAnalysis.AverageRating > 0)
            {
                prompt.AppendLine($"Средний рейтинг: {marketData.ReviewAnalysis.AverageRating:F1}/5");
                if (marketData.ReviewAnalysis.CommonPositiveKeywords.Any())
                {
                    prompt.AppendLine("Частые положительные отзывы:");
                    foreach (var keyword in marketData.ReviewAnalysis.CommonPositiveKeywords.Take(5))
                        prompt.AppendLine($"- {keyword}");
                }
                if (marketData.ReviewAnalysis.CommonNegativeKeywords.Any())
                {
                    prompt.AppendLine("Частые отрицательные отзывы:");
                    foreach (var keyword in marketData.ReviewAnalysis.CommonNegativeKeywords.Take(5))
                        prompt.AppendLine($"- {keyword}");
                }
                prompt.AppendLine();
            }
            
            // Примеры товаров
            if (marketData.Products.Any(p => p.Url.Contains("wildberries.ru")))
            {
                prompt.AppendLine("Примеры товаров Wildberries:");
                foreach (var product in marketData.Products.Where(p => p.Url.Contains("wildberries.ru")).Take(3))
                {
                    prompt.AppendLine($"- {product.Title} | {product.Price} | Рейтинг: {product.Rating}");
                }
                prompt.AppendLine();
            }
            
            prompt.AppendLine("Проанализируй рынок и дай рекомендации для запуска товара в этой категории.");
            prompt.AppendLine("Не размышляй, только факты и нужная информация!");

            return prompt.ToString();
        }

        private MarketAnalysis ParseMarketAnalysis(string content, string rawResponse, MarketAnalysis originalData)
        {
            var analysis = new MarketAnalysis
            {
                SearchQuery = originalData.SearchQuery,
                AnalysisDate = originalData.AnalysisDate,
                Products = originalData.Products,
                Reviews = originalData.Reviews,
                PriceAnalysis = originalData.PriceAnalysis,
                ReviewAnalysis = originalData.ReviewAnalysis,
                RawResponse = rawResponse
            };

            try
            {
                // Убираем форматирование
                content = content.Replace("**", "").Replace("•", "-");

                // Парсим секции
                ParseSection(content, "Сильные стороны рынка:", analysis.Strengths);
                ParseSection(content, "Слабые стороны рынка:", analysis.Weaknesses);
                ParseSection(content, "Возможности:", analysis.Opportunities);
                ParseSection(content, "Рекомендации:", analysis.Recommendations);

                // Парсим прогноз
                var forecastIndex = content.IndexOf("Прогноз рынка:");
                if (forecastIndex >= 0)
                {
                    var forecastStart = forecastIndex + "Прогноз рынка:".Length;
                    var forecastEnd = content.IndexOf("\n\n", forecastStart);
                    analysis.MarketForecast = forecastEnd > forecastStart
                        ? content[forecastStart..forecastEnd].Trim()
                        : content[forecastStart..].Trim();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при парсинге ответа анализа рынка");
            }

            return analysis;
        }
    }
}