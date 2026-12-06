namespace Trivium.Dispatch;

/// <summary>Answers whether the matched route may run. A denial stops the update; it never falls back.</summary>
public interface IUpdateGuard
{
    /// <summary>Evaluates the guard for the update.</summary>
    /// <param name="ctx">The update context, including the matched route.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The decision.</returns>
    ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct);
}
