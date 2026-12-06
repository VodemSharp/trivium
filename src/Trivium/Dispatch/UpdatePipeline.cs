namespace Trivium.Dispatch;

/// <summary>The remainder of the middleware pipeline.</summary>
/// <param name="ctx">The update context.</param>
/// <returns>A task that completes when the rest of the pipeline finishes.</returns>
public delegate ValueTask UpdatePipeline(TriviumContext ctx);
