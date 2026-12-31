using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Trivium.Dispatch;
using Trivium.Updates;

namespace Trivium.Docs.Snippets.Concepts;

[SuppressMessage(
    "ReSharper",
    "PropertyCanBeMadeInitOnly.Global",
    Justification = "Options binding assigns properties after construction.")]
internal sealed class AdminOptions
{
    public long OwnerUserId { get; set; }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class OwnerOnlyAttribute : Attribute, IUpdateGuard
{
    public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ct.ThrowIfCancellationRequested();

        var optionsAccessor = ctx.Services.GetRequiredService<IOptions<AdminOptions>>();
        var options = optionsAccessor.Value;
        var allowed = ctx.Envelope.Actor is UserActor actor && actor.UserId.Value == options.OwnerUserId;
        var result = allowed
            ? GuardResult.Allow
            : GuardResult.Deny("Only the configured owner can run this command.");

        return ValueTask.FromResult(result);
    }
}
