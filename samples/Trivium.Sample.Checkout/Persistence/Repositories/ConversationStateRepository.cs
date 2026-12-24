using System.Collections.Concurrent;
using Trivium.Sample.Checkout.Persistence.Models;
using Trivium.Sample.Checkout.ValueObjects;

namespace Trivium.Sample.Checkout.Persistence.Repositories;

/// <summary>
/// In-memory conversation state for the sample. Keys, payloads, versions and timestamps mirror the PostgreSQL sample's
/// repository; production bots replace it with their own database and idempotent payment fulfilment.
/// </summary>
internal sealed class ConversationStateRepository
{
    private const int FirstPassNumber = 4821;

    private readonly ConcurrentDictionary<ConversationStateKey, ConversationState<PassOrder>> _passes = new();
    private readonly ConcurrentDictionary<string, byte> _claimedRefunds = new(StringComparer.Ordinal);
    private readonly TimeProvider _timeProvider;
    private int _lastNumber = FirstPassNumber - 1;

    public ConversationStateRepository(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        _timeProvider = timeProvider;
    }

    internal int AllocateNumber()
    {
        return Interlocked.Increment(ref _lastNumber);
    }

    internal Task<bool> ExistsAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult(_passes.ContainsKey(key));
    }

    internal Task<ConversationState<PassOrder>?> FindAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult(_passes.GetValueOrDefault(key));
    }

    internal Task<ConversationState<PassOrder>> UpsertAsync(
        ConversationStateKey key,
        PassOrder payload,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow();
        var nextState = _passes.AddOrUpdate(
            key,
            _ => new ConversationState<PassOrder>(payload, 1, now, now),
            (_, existing) => new ConversationState<PassOrder>(
                payload,
                existing.Version + 1,
                existing.CreatedAt,
                now));

        return Task.FromResult(nextState);
    }

    internal Task<bool> DeleteAsync(ConversationStateKey key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult(_passes.TryRemove(key, out _));
    }

    internal bool TryClaimRefund(string telegramPaymentChargeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(telegramPaymentChargeId);

        return _claimedRefunds.TryAdd(telegramPaymentChargeId, 0);
    }

    internal void ReleaseRefundClaim(string telegramPaymentChargeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(telegramPaymentChargeId);

        _ = _claimedRefunds.TryRemove(telegramPaymentChargeId, out _);
    }
}
