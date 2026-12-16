using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Hosting.Logging;

/// <summary>
/// Logs updates whose kind Trivium does not recognize, then forwards them to the bot's dispatcher so an optional
/// catch-all route can handle them.
/// </summary>
internal sealed partial class LoggingUpdateDispatcher : IUpdateDispatcher
{
    private readonly IUpdateDispatcher _inner;
    private readonly string _botName;
    private readonly ILogger<LoggingUpdateDispatcher> _logger;

    internal LoggingUpdateDispatcher(
        IUpdateDispatcher inner,
        string botName,
        ILogger<LoggingUpdateDispatcher> logger)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(botName);
        ArgumentNullException.ThrowIfNull(logger);

        _inner = inner;
        _botName = botName;
        _logger = logger;
    }

    /// <inheritdoc />
    public ValueTask<DispatchResult> DispatchAsync(BotId botId, Update update, CancellationToken ct)
    {
        return DispatchAsync(botId, update, IngressMode.Run, ct);
    }

    /// <inheritdoc />
    public ValueTask<DispatchResult> DispatchAsync(
        BotId botId,
        Update update,
        IngressMode ingressMode,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (update.Type.ToUpdateKind() is UpdateKind.Unknown)
        {
            LogUnknownUpdate(botId, update.Id);
        }

        return _inner.DispatchAsync(botId, update, ingressMode, ct);
    }

    private void LogUnknownUpdate(BotId botId, int updateId)
    {
        using var scope = _logger.BeginScope(
            UpdateLogScope.Create(botId.Value, _botName, updateId, UpdateKind.Unknown, route: null));

        LogUnknownUpdateReceived(_logger, updateId, _botName, botId.Value);
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "UnknownUpdateReceived",
        Level = LogLevel.Warning,
        Message = "Update {UpdateId} for bot {BotName} ({BotId}) has an unrecognized update kind.")]
    private static partial void LogUnknownUpdateReceived(
        ILogger logger,
        int updateId,
        string botName,
        long botId);
}
