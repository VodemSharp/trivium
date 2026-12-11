using Microsoft.Extensions.Logging;
using Trivium.Dispatch;

namespace Trivium.Hosting.Logging;

/// <summary>
/// Opens the per-update log scope around the middleware pipeline and the handler. The hosting registration installs it
/// as the outermost middleware, so application middleware and handlers log with the bot, update and route attached.
/// </summary>
internal sealed class UpdateLogScopeMiddleware(ILogger<UpdateLogScopeMiddleware> logger) : IUpdateMiddleware
{
    /// <inheritdoc />
    public async ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentNullException.ThrowIfNull(pipeline);

        using var scope = logger.BeginScope(UpdateLogScope.Create(ctx));

        await pipeline(ctx);
    }
}
