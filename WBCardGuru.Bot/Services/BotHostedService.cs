using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using WBCardGuru.Bot.Services;

namespace WBCardGuru.Bot.Services;

public class BotHostedService : BackgroundService
{
    private readonly ITelegramBotClient _botClient;
    private readonly TelegramBotService _botService;
    private readonly ILogger<BotHostedService> _logger;

    public BotHostedService(
        ITelegramBotClient botClient,
        TelegramBotService botService,
        ILogger<BotHostedService> logger)
    {
        _botClient = botClient;
        _botService = botService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var me = await _botClient.GetMeAsync(stoppingToken);
            _logger.LogInformation("Бот {BotName} запущен", me.Username);

            var receiverOptions = new ReceiverOptions
            {
                AllowedUpdates = new[] { UpdateType.Message, UpdateType.CallbackQuery },
                ThrowPendingUpdates = true
            };

            _logger.LogInformation("Начинаю получение обновлений...");
            
            _botClient.StartReceiving(
                updateHandler: HandleUpdateAsync,
                pollingErrorHandler: HandlePollingErrorAsync,
                receiverOptions: receiverOptions,
                cancellationToken: stoppingToken
            );

            _logger.LogInformation("Бот успешно запущен и готов к работе");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при запуске бота");
            throw;
        }
    }

    private async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Получено обновление: {UpdateType}", update.Type);
            
            if (update.Message != null)
            {
                _logger.LogInformation("Получено сообщение от пользователя {UserId}: {MessageText}", 
                    update.Message.From?.Id, 
                    update.Message.Text);
            }

            await _botService.HandleUpdateAsync(update);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обработке обновления");
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        var errorMessage = exception switch
        {
            ApiRequestException apiRequestException => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
            _ => exception.ToString()
        };

        _logger.LogError("Ошибка при получении обновлений: {ErrorMessage}", errorMessage);
        return Task.CompletedTask;
    }
} 