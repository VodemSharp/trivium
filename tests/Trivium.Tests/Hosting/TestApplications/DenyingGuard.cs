using Trivium.Dispatch;

namespace Trivium.Tests.Hosting.TestApplications;

internal sealed class DenyingGuard : IUpdateGuard
{
    public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ValueTask.FromResult(GuardResult.Deny("blocked"));
    }
}
