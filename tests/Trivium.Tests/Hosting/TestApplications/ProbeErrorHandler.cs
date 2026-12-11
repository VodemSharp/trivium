using Trivium.Dispatch;

namespace Trivium.Tests.Hosting.TestApplications;

internal sealed class ProbeErrorHandler : IUpdateErrorHandler
{
    public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
    {
        return ValueTask.CompletedTask;
    }
}
