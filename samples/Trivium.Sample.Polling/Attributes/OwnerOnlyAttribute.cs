using Microsoft.Extensions.Options;
using Trivium.Dispatch;
using Trivium.Sample.Polling.Options;
using Trivium.Updates;

namespace Trivium.Sample.Polling.Attributes;

/// <summary>
/// Allows a route only when the update actor is the Telegram user configured as <c>Telegram:OwnerUserId</c>. The
/// attribute is an ordinary <see cref="IUpdateGuard"/>; the generator attaches it to every route in the annotated class.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class OwnerOnlyAttribute : Attribute, IUpdateGuard
{
    /// <inheritdoc />
    public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ct.ThrowIfCancellationRequested();

        var optionsAccessor = ctx.Services.GetRequiredService<IOptions<SampleOptions>>();
        var options = optionsAccessor.Value;
        var allowed = ctx.Envelope.Actor is UserActor actor && actor.UserId.Value == options.OwnerUserId;
        var result = allowed
            ? GuardResult.Allow
            : GuardResult.Deny("Only the configured owner can run this command.");

        return ValueTask.FromResult(result);
    }
}
