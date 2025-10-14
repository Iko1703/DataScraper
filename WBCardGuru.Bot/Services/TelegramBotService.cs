using System.Text;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WBCardGuru.Bot.Models;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace WBCardGuru.Bot.Services
{
    public class TelegramBotService
    {
        private readonly ITelegramBotClient _botClient;
        private readonly WildberriesParserService _parserService;
        private readonly OpenRouterService _analysisService;
        private readonly MarketAnalysisService _marketAnalysisService;
        private readonly ILogger<TelegramBotService> _logger;

        public TelegramBotService(
            ITelegramBotClient botClient,
            WildberriesParserService parserService,
            OpenRouterService analysisService,
            MarketAnalysisService marketAnalysisService,
            ILogger<TelegramBotService> logger)
        {
            _botClient = botClient;
            _parserService = parserService;
            _analysisService = analysisService;
            _marketAnalysisService = marketAnalysisService;
            _logger = logger;
        }

        public async Task HandleUpdateAsync(Update update)
        {
            if (update.Message?.Text == null)
                return;

            var chatId = update.Message.Chat.Id;
            var messageText = update.Message.Text;

            try
            {
                _logger.LogInformation("Обработка сообщения: {MessageText}", messageText);

                if (messageText.StartsWith("/start"))
                {
                    await SendWelcomeMessageAsync(chatId);
                    return;
                }

                if (messageText.StartsWith("/market"))
                {
                    await HandleMarketAnalysisAsync(chatId, messageText);
                    return;
                }

                if (messageText.StartsWith("https://www.wildberries.ru/catalog/"))
                {
                    await HandleProductLinkAsync(chatId, messageText);
                    return;
                }

                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "Пожалуйста, отправьте ссылку на карточку товара с Wildberries.",
                    parseMode: ParseMode.Html
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при обработке сообщения");
                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "Произошла ошибка при обработке вашего запроса. Пожалуйста, попробуйте позже."
                );
            }
        }

        private async Task SendWelcomeMessageAsync(long chatId)
        {
            var welcomeMessage = new StringBuilder();
            welcomeMessage.AppendLine("👋 Привет! Я бот для анализа товаров на маркетплейсах.");
            welcomeMessage.AppendLine("\n📝 Что я умею:");
            welcomeMessage.AppendLine("• Анализировать карточки товаров");
            welcomeMessage.AppendLine("• Анализировать рынок по категориям");
            welcomeMessage.AppendLine("• Давать рекомендации по улучшению");
            welcomeMessage.AppendLine("• Оценивать потенциал роста конверсии");
            welcomeMessage.AppendLine("\n🔍 Команды:");
            welcomeMessage.AppendLine("• <b>/market [товар]</b> - анализ рынка (например: /market солнечные очки)");
            welcomeMessage.AppendLine("• <b>ссылка на товар</b> - анализ конкретной карточки");
            welcomeMessage.AppendLine("\n📊 Я проанализирую данные и дам рекомендации!");

            await _botClient.SendTextMessageAsync(
                chatId: chatId,
                text: welcomeMessage.ToString(),
                parseMode: ParseMode.Html
            );
        }

        private async Task HandleProductLinkAsync(long chatId, string productUrl)
        {
            await _botClient.SendTextMessageAsync(
                chatId: chatId,
                text: "⏳ Начинаю анализ карточки товара..."
            );

            IWebDriver driver = null;
            try
            {
                var options = new ChromeOptions();
                // options.AddArgument("--headless"); // Отключено для отладки
                options.AddArgument("--disable-gpu");
                options.AddArgument("--no-sandbox");
                options.AddArgument("--window-size=1200,800");
                options.AddArgument("--disable-blink-features=AutomationControlled");
                options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                driver = new ChromeDriver(options);

                var productData = await _parserService.ParseProductAsync(driver, productUrl);
                // Если это Ozon, логируем результат
                if (productUrl.Contains("ozon.ru"))
                {
                    _logger.LogInformation($"Результат парсинга Ozon: {System.Text.Json.JsonSerializer.Serialize(productData)}");
                }
                var analysis = await _analysisService.AnalyzeProductAsync(productData);

                var response = new StringBuilder();
                response.AppendLine("📊 <b>Результаты анализа карточки товара:</b>\n");

                response.AppendLine("✅ <b>Сильные стороны:</b>");
                foreach (var strength in analysis.Strengths)
                {
                    response.AppendLine($"- {strength}");
                }

                response.AppendLine("\n🔧 <b>Возможности для улучшения:</b>");
                foreach (var improvement in analysis.Improvements)
                {
                    response.AppendLine($"- {improvement}");
                }

                response.AppendLine("\n💡 <b>Рекомендации:</b>");
                foreach (var recommendation in analysis.Recommendations)
                {
                    response.AppendLine($"- {recommendation}");
                }

                response.AppendLine($"\n📈 <b>Прогноз:</b>\n{analysis.Forecast}");

                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: response.ToString(),
                    parseMode: ParseMode.Html
                );

                //// Отправляем сырой ответ отдельным сообщением (если не слишком большой)
                //if (analysis.RawResponse.Length < 4000)
                //{
                //    await _botClient.SendTextMessageAsync(
                //        chatId: chatId,
                //        text: $"<code>{EscapeHtml(analysis.RawResponse)}</code>",
                //        parseMode: ParseMode.Html
                //    );
                //}
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при анализе товара");
                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "😔 К сожалению, не удалось проанализировать карточку товара. Пожалуйста, проверьте ссылку и попробуйте снова."
                );
            }
            finally
            {
                driver?.Quit();
                driver?.Dispose();
            }
        }

        private async Task HandleMarketAnalysisAsync(long chatId, string messageText)
        {
            // Извлекаем поисковый запрос из команды
            var searchQuery = messageText.Replace("/market", "").Trim();
            
            if (string.IsNullOrEmpty(searchQuery))
            {
                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "🔍 Использование команды:\n/market [название товара]\n\nПример: /market солнечные очки",
                    parseMode: ParseMode.Html
                );
                return;
            }

            await _botClient.SendTextMessageAsync(
                chatId: chatId,
                text: $"🔍 Начинаю анализ рынка для: <b>{searchQuery}</b>\n\n⏳ Это может занять несколько минут...",
                parseMode: ParseMode.Html
            );

            try
            {
                var marketAnalysis = await _marketAnalysisService.AnalyzeMarketAsync(searchQuery, 5);

                var response = new StringBuilder();
                response.AppendLine($"📊 <b>Анализ рынка: {searchQuery}</b>\n");

                // Статистика
                response.AppendLine("📈 <b>Статистика:</b>");
                response.AppendLine($"• Товаров на Wildberries: {marketAnalysis.Products.Count(p => p.Url.Contains("wildberries.ru"))}");
                response.AppendLine($"• Товаров на Ozon: {marketAnalysis.Products.Count(p => p.Url.Contains("ozon.ru"))}");
                response.AppendLine($"• Всего отзывов: {marketAnalysis.ReviewAnalysis.TotalReviews}");
                
                if (marketAnalysis.PriceAnalysis.OverallAveragePrice > 0)
                {
                    response.AppendLine($"• Средняя цена: {marketAnalysis.PriceAnalysis.OverallAveragePrice:F0}₽");
                    response.AppendLine($"• Диапазон цен: {marketAnalysis.PriceAnalysis.MinPrice:F0}₽ - {marketAnalysis.PriceAnalysis.MaxPrice:F0}₽");
                }
                
                if (marketAnalysis.ReviewAnalysis.AverageRating > 0)
                {
                    response.AppendLine($"• Средний рейтинг: {marketAnalysis.ReviewAnalysis.AverageRating:F1}/5");
                }

                response.AppendLine("\n✅ <b>Сильные стороны рынка:</b>");
                foreach (var strength in marketAnalysis.Strengths.Take(3))
                {
                    response.AppendLine($"- {strength}");
                }

                response.AppendLine("\n⚠️ <b>Слабые стороны рынка:</b>");
                foreach (var weakness in marketAnalysis.Weaknesses.Take(3))
                {
                    response.AppendLine($"- {weakness}");
                }

                response.AppendLine("\n💡 <b>Возможности:</b>");
                foreach (var opportunity in marketAnalysis.Opportunities.Take(3))
                {
                    response.AppendLine($"- {opportunity}");
                }

                response.AppendLine("\n🎯 <b>Рекомендации:</b>");
                foreach (var recommendation in marketAnalysis.Recommendations.Take(3))
                {
                    response.AppendLine($"- {recommendation}");
                }

                response.AppendLine($"\n📈 <b>Прогноз рынка:</b>\n{marketAnalysis.MarketForecast}");

                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: response.ToString(),
                    parseMode: ParseMode.Html
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при анализе рынка");
                await _botClient.SendTextMessageAsync(
                    chatId: chatId,
                    text: "😔 К сожалению, не удалось проанализировать рынок. Пожалуйста, попробуйте позже."
                );
            }
        }

        private string EscapeHtml(string text)
        {
            return text.Replace("&", "&amp;")
                       .Replace("<", "&lt;")
                       .Replace(">", "&gt;");
        }
    }
}