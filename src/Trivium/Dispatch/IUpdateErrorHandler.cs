namespace Trivium.Dispatch;

/// <summary>Handles an exception that escapes a guard, middleware or handler.</summary>
public interface IUpdateErrorHandler
{
    // ReSharper disable once UnusedParameter.Global
    /// <summary>Handles the exception. Cancellation is not reported as an error and never reaches this method.</summary>
    /// <param name="ctx">The update context.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when the exception is handled.</returns>
    ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct);
}
