using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace SmartAttendance.Application.Services;

public class TelegramBotService
{
    private readonly TelegramBotClient _botClient;
    private readonly string? _chatId;
    public TelegramBotService(IConfiguration configuration)
    {
        
        var botToken = configuration.GetValue<string>("Telegram:BotToken")
                       ?? throw new ArgumentNullException(nameof(configuration), "bot token null");
        botToken = botToken.Trim();
        var chatId = configuration.GetValue<string>("Telegram:ChatId");
        _botClient = new TelegramBotClient(botToken);
        _chatId = chatId ?? throw new ArgumentNullException(nameof(configuration), "bot token null"); ;
    }

    public async Task SendNotificationMessageAsync(string message)
    {
        try
        {
            await _botClient.SendMessage(
                chatId: _chatId!,
                text: message,
                parseMode: ParseMode.Markdown
            );
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Message: {ex.Message} | StackTrace: {ex.StackTrace}");
        }
    }
}