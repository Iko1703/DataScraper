using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using WBCardGuru.Bot.Services;

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        // Добавляем конфигурацию в сервисы
        services.AddSingleton<IConfiguration>(configuration);

        // Отладочная информация
        Console.WriteLine("Configuration sections:");
        foreach (var section in configuration.GetChildren())
        {
            Console.WriteLine($"Section: {section.Key}");
            foreach (var child in section.GetChildren())
            {
                Console.WriteLine($"  {child.Key}: {child.Value}");
            }
        }

        // Регистрация сервисов
        var botToken = configuration["TelegramBot:Token"];
        Console.WriteLine($"Bot token from config: {botToken}");

        if (string.IsNullOrEmpty(botToken))
        {
            throw new InvalidOperationException("Telegram bot token not found in configuration");
        }
        
        services.AddSingleton<ITelegramBotClient>(new TelegramBotClient(botToken));
        services.AddSingleton<TelegramBotService>();
        services.AddSingleton<WildberriesParserService>();
        services.AddSingleton<OzonParserService>();
        services.AddSingleton<OpenRouterService>();
        
        // Новые сервисы для анализа рынка
        services.AddSingleton<MarketplaceSearchService>();
        services.AddSingleton<ReviewAnalysisService>();
        services.AddSingleton<MarketAnalysisService>();
        
        services.AddHostedService<BotHostedService>();
    })
    .Build();

await host.RunAsync();
