namespace Trivium.AspNetCore.Webhooks;

/// <summary>Limits how many AfterProcess webhook updates one bot handles at the same time.</summary>
internal sealed class WebhookConcurrencyGate : IDisposable
{
    private readonly SemaphoreSlim _slots;

    internal WebhookConcurrencyGate(int limit)
    {
        _slots = new SemaphoreSlim(limit, limit);
    }

    internal bool TryEnter()
    {
        return _slots.Wait(0);
    }

    internal void Exit()
    {
        _slots.Release();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _slots.Dispose();
    }
}
