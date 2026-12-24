using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Sample.Checkout.Services;

/// <summary>Best-effort cleanup of a bot message that a newer message has replaced.</summary>
internal sealed partial class MessageCleanupService(ILogger<MessageCleanupService> logger)
{
    internal async Task DeleteSupersededAsync(
        TriviumContext ctx,
        ChatId chatId,
        int messageId,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        if (messageId == 0)
        {
            return;
        }

        try
        {
            await ctx.BotClient.DeleteMessage(chatId.Value, messageId, cancellationToken: ct);
        }
        catch (ApiRequestException exception)
        {
            LogDeleteFailed(logger, messageId, exception);
        }
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "DeleteSupersededMessageFailed",
        Level = LogLevel.Warning,
        Message = "Could not delete superseded message {MessageId}; its replacement was already sent.")]
    private static partial void LogDeleteFailed(ILogger logger, int messageId, Exception exception);
}
