using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Deduplication;

/// <summary>
/// A bounded, single-process deduplicator driven by <see cref="TimeProvider"/>. Entries reset on restart and are not
/// shared between instances, so a horizontally scaled deployment needs a shared backend implementing
/// <see cref="IUpdateDeduplicator"/>. When the capacity is reached, the entry with the earliest expiry is evicted.
/// </summary>
public sealed class InMemoryUpdateDeduplicator : IUpdateDeduplicator
{
    private readonly Lock _gate = new();
    private readonly Dictionary<DeduplicationKey, Entry> _entries = [];
    private readonly PriorityQueue<Expiry, DateTimeOffset> _expiryQueue = new();
    private readonly TimeSpan _lease;
    private readonly TimeSpan _window;
    private readonly int _capacity;
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes the deduplicator from the configured lease, window and capacity.</summary>
    /// <param name="options">The deduplication options.</param>
    /// <param name="timeProvider">The clock; defaults to <see cref="TimeProvider.System"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">Thrown when the lease, window or capacity is not positive.</exception>
    public InMemoryUpdateDeduplicator(DeduplicationOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Lease <= TimeSpan.Zero)
        {
            throw new TriviumConfigurationException("The deduplication lease must be positive.");
        }

        if (options.Window <= TimeSpan.Zero)
        {
            throw new TriviumConfigurationException("The deduplication window must be positive.");
        }

        if (options.Capacity <= 0)
        {
            throw new TriviumConfigurationException("The deduplication capacity must be positive.");
        }

        _lease = options.Lease;
        _window = options.Window;
        _capacity = options.Capacity;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public ValueTask<DeduplicationResult> TryBeginAsync(BotId botId, UpdateId updateId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow();
        var key = new DeduplicationKey(botId, updateId);

        lock (_gate)
        {
            Purge(now);

            if (_entries.TryGetValue(key, out var existing))
            {
                return new ValueTask<DeduplicationResult>(
                    existing.Completed ? DeduplicationResult.Duplicate : DeduplicationResult.InProgress);
            }

            EvictIfFull();

            var entry = new Entry(false, now + _lease);

            _entries.Add(key, entry);
            _expiryQueue.Enqueue(new Expiry(key, entry), entry.ExpiresAt);

            return new ValueTask<DeduplicationResult>(DeduplicationResult.Accepted);
        }
    }

    /// <inheritdoc />
    public ValueTask CompleteAsync(BotId botId, UpdateId updateId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow();
        var key = new DeduplicationKey(botId, updateId);

        lock (_gate)
        {
            Purge(now);

            if (!_entries.TryGetValue(key, out var entry) || entry.Completed)
            {
                return ValueTask.CompletedTask;
            }

            var completed = new Entry(true, now + _window);

            _entries[key] = completed;
            _expiryQueue.Enqueue(new Expiry(key, completed), completed.ExpiresAt);
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask AbandonAsync(BotId botId, UpdateId updateId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow();
        var key = new DeduplicationKey(botId, updateId);

        lock (_gate)
        {
            Purge(now);

            if (!_entries.TryGetValue(key, out var entry) || entry.Completed)
            {
                return ValueTask.CompletedTask;
            }

            _entries.Remove(key);
        }

        return ValueTask.CompletedTask;
    }

    private void Purge(DateTimeOffset now)
    {
        while (_expiryQueue.TryPeek(out var expiry, out var expiresAt) && expiresAt <= now)
        {
            _expiryQueue.Dequeue();
            RemoveIfCurrent(expiry);
        }
    }

    private void EvictIfFull()
    {
        while (_entries.Count >= _capacity)
        {
            if (!_expiryQueue.TryDequeue(out var expiry, out _))
            {
                return;
            }

            RemoveIfCurrent(expiry);
        }
    }

    private void RemoveIfCurrent(Expiry expiry)
    {
        if (_entries.TryGetValue(expiry.Key, out var entry) && ReferenceEquals(entry, expiry.Entry))
        {
            _entries.Remove(expiry.Key);
        }
    }

    private sealed class Entry(bool completed, DateTimeOffset expiresAt)
    {
        internal bool Completed { get; } = completed;

        internal DateTimeOffset ExpiresAt { get; } = expiresAt;
    }

    private sealed class Expiry(DeduplicationKey key, Entry entry)
    {
        internal DeduplicationKey Key { get; } = key;

        internal Entry Entry { get; } = entry;
    }

    private readonly struct DeduplicationKey(BotId botId, UpdateId updateId) : IEquatable<DeduplicationKey>
    {
        private readonly BotId _botId = botId;
        private readonly UpdateId _updateId = updateId;

        public bool Equals(DeduplicationKey other)
        {
            return _botId.Equals(other._botId) && _updateId.Equals(other._updateId);
        }

        public override bool Equals(object? obj)
        {
            return obj is DeduplicationKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_botId, _updateId);
        }
    }
}
