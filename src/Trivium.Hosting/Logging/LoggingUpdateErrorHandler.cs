using Microsoft.Extensions.Logging;
using Trivium.Dispatch;

namespace Trivium.Hosting.Logging;

/// <summary>
/// The default error handler: logs the bot, the update, the matched route and the exception at error level.
/// </summary>
public sealed partial class LoggingUpdateErrorHandler : IUpdateErrorHandler
{
    private readonly ILogger<LoggingUpdateErrorHandler> _logger;

    /// <summary>Initializes the handler.</summary>
    /// <param name="logger">The logger that receives the failure.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="logger"/> is <see langword="null"/>.</exception>
    public LoggingUpdateErrorHandler(ILogger<LoggingUpdateErrorHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);

        _logger = logger;
    }

    /// <inheritdoc />
    public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(exception);

        using var scope = _logger.BeginScope(UpdateLogScope.Create(ctx));

        if (ctx.Match is { } match)
        {
            LogUpdateFailed(
                _logger,
                exception,
                ctx.Envelope.UpdateId.Value,
                ctx.Envelope.BotId.Value,
                match.Route.Id.Value);
        }
        else
        {
            LogUpdateFailedWithoutRoute(_logger, exception, ctx.Envelope.UpdateId.Value, ctx.Envelope.BotId.Value);
        }

        return ValueTask.CompletedTask;
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "UpdateFailed",
        Level = LogLevel.Error,
        Message = "Update {UpdateId} for bot {BotId} failed on route {RouteId}.")]
    private static partial void LogUpdateFailed(
        ILogger logger,
        Exception exception,
        int updateId,
        long botId,
        int routeId);

    [LoggerMessage(
        EventId = 2,
        EventName = "UpdateFailedWithoutRoute",
        Level = LogLevel.Error,
        Message = "Update {UpdateId} for bot {BotId} failed without a matched route.")]
    private static partial void LogUpdateFailedWithoutRoute(
        ILogger logger,
        Exception exception,
        int updateId,
        long botId);
}
