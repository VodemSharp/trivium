namespace Trivium.Dispatch;

/// <summary>Wraps the handler with imperative before and after behavior.</summary>
public interface IUpdateMiddleware
{
    /// <summary>Runs the middleware around the rest of the pipeline.</summary>
    /// <param name="ctx">The update context.</param>
    /// <param name="pipeline">The rest of the pipeline; not calling it short-circuits the update.</param>
    /// <returns>A task that completes when the middleware and the rest of the pipeline finish.</returns>
    ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline);
}
