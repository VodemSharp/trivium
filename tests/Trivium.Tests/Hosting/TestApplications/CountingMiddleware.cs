using Trivium.Dispatch;

namespace Trivium.Tests.Hosting.TestApplications;

internal sealed class CountingMiddleware : IUpdateMiddleware
{
    private int _calls;

    internal int Calls => Volatile.Read(ref _calls);

    public ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
    {
        Interlocked.Increment(ref _calls);

        return pipeline(ctx);
    }
}
