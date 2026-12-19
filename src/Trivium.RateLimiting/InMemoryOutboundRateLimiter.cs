using Trivium.Exceptions;
using Trivium.Hosting.RateLimiting;
using Trivium.Identifiers;

namespace Trivium.RateLimiting;

/// <summary>
/// A single-process outbound limiter driven by <see cref="TimeProvider"/>. It applies Telegram's aggregate, per-chat
/// and per-group limits with sliding windows, queues waiting requests asynchronously and never blocks a thread.
/// </summary>
public sealed class InMemoryOutboundRateLimiter : IOutboundRateLimiter
{
    private readonly OutboundRateLimitOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _gate = new();
    private readonly Dictionary<BotId, BotState> _bots = [];

    /// <summary>Initializes the limiter from Telegram-aware limit options.</summary>
    /// <param name="options">The outbound rate limit options.</param>
    /// <param name="timeProvider">The clock; defaults to <see cref="TimeProvider.System"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">Thrown when a limit, period or queue limit is invalid.</exception>
    public InMemoryOutboundRateLimiter(OutboundRateLimitOptions options, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        ValidatePositive(options.AggregateLimit, "aggregate limit");
        ValidatePeriod(options.AggregatePeriod, "aggregate period");
        ValidatePositive(options.PrivateChatLimit, "private chat limit");
        ValidatePeriod(options.PrivateChatPeriod, "private chat period");
        ValidatePositive(options.GroupLimit, "group limit");
        ValidatePeriod(options.GroupPeriod, "group period");

        if (options.QueueLimit < 0)
        {
            throw new TriviumConfigurationException("The outbound rate limit queue limit must not be negative.");
        }

        _options = new OutboundRateLimitOptions
        {
            AggregateLimit = options.AggregateLimit,
            AggregatePeriod = options.AggregatePeriod,
            PrivateChatLimit = options.PrivateChatLimit,
            PrivateChatPeriod = options.PrivateChatPeriod,
            GroupLimit = options.GroupLimit,
            GroupPeriod = options.GroupPeriod,
            QueueLimit = options.QueueLimit
        };

        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async ValueTask<OutboundRateLimitResult> AcquireAsync(OutboundRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var state = GetOrCreateBotState(request.BotId);
        var waiting = false;

        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                TimeSpan delay;

                lock (state.Gate)
                {
                    if (state.TryReserve(request, _timeProvider.GetUtcNow(), _options, out delay))
                    {
                        return OutboundRateLimitResult.Acquired;
                    }

                    if (!waiting)
                    {
                        if (state.WaitingCount >= _options.QueueLimit)
                        {
                            return OutboundRateLimitResult.Rejected;
                        }

                        state.WaitingCount++;
                        waiting = true;
                    }
                }

                await Task.Delay(delay, _timeProvider, ct);
            }
        }
        finally
        {
            if (waiting)
            {
                lock (state.Gate)
                {
                    state.WaitingCount--;
                }
            }
        }
    }

    private static void ValidatePositive(int value, string name)
    {
        if (value <= 0)
        {
            throw new TriviumConfigurationException(
                $"The outbound rate limit {name} must be positive.");
        }
    }

    private static void ValidatePeriod(TimeSpan value, string name)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new TriviumConfigurationException(
                $"The outbound rate limit {name} must be positive.");
        }
    }

    private BotState GetOrCreateBotState(BotId botId)
    {
        lock (_gate)
        {
            if (_bots.TryGetValue(botId, out var state))
            {
                return state;
            }

            var created = new BotState();

            _bots.Add(botId, created);

            return created;
        }
    }

    private sealed class BotState
    {
        private readonly WindowCounter _aggregate = new();
        private readonly Dictionary<string, ChatWindow> _chats = [];
        private readonly PriorityQueue<ChatWindow, DateTimeOffset> _expiries = new();

        internal Lock Gate { get; } = new();
        internal int WaitingCount { get; set; }

        internal bool TryReserve(
            OutboundRequest request,
            DateTimeOffset now,
            OutboundRateLimitOptions options,
            out TimeSpan delay)
        {
            _aggregate.Prune(now, options.AggregatePeriod);
            PurgeExpiredChats(now);

            var aggregateReady = _aggregate.Count < options.AggregateLimit;
            var aggregateDelay = aggregateReady
                ? TimeSpan.Zero
                : _aggregate.GetDelay(now, options.AggregatePeriod);

            ChatWindow? chat = null;
            var chatReady = true;
            var chatDelay = TimeSpan.Zero;

            if (request.ChatKey is { } chatKey)
            {
                var limit = request.IsGroup ? options.GroupLimit : options.PrivateChatLimit;
                var period = request.IsGroup ? options.GroupPeriod : options.PrivateChatPeriod;

                chat = GetOrCreateChat(chatKey, now, period);
                chat.Window.Prune(now, period);
                chatReady = chat.Window.Count < limit;
                chatDelay = chatReady
                    ? TimeSpan.Zero
                    : chat.Window.GetDelay(now, period);
            }

            if (aggregateReady && chatReady)
            {
                _aggregate.Record(now);

                if (chat is not null)
                {
                    chat.Window.Record(now);
                    chat.ExpiresAt = now + (request.IsGroup ? options.GroupPeriod : options.PrivateChatPeriod);
                    _expiries.Enqueue(chat, chat.ExpiresAt);
                }

                delay = TimeSpan.Zero;

                return true;
            }

            delay = aggregateDelay > chatDelay ? aggregateDelay : chatDelay;

            return false;
        }

        private ChatWindow GetOrCreateChat(
            string chatKey,
            DateTimeOffset now,
            TimeSpan period)
        {
            if (_chats.TryGetValue(chatKey, out var existing))
            {
                return existing;
            }

            var created = new ChatWindow(chatKey, now, period);

            _chats.Add(chatKey, created);
            _expiries.Enqueue(created, created.ExpiresAt);

            return created;
        }

        private void PurgeExpiredChats(DateTimeOffset now)
        {
            while (_expiries.TryPeek(out var chat, out var expiresAt) && expiresAt <= now)
            {
                _expiries.Dequeue();

                if (chat.ExpiresAt > now)
                {
                    continue;
                }

                if (_chats.TryGetValue(chat.Key, out var current) && ReferenceEquals(current, chat))
                {
                    _chats.Remove(chat.Key);
                }
            }
        }
    }

    private sealed class ChatWindow(string key, DateTimeOffset now, TimeSpan period)
    {
        internal string Key { get; } = key;
        internal WindowCounter Window { get; } = new();
        internal DateTimeOffset ExpiresAt { get; set; } = now + period;
    }

    private sealed class WindowCounter
    {
        private readonly Queue<DateTimeOffset> _timestamps = new();

        internal int Count => _timestamps.Count;

        internal void Prune(DateTimeOffset now, TimeSpan period)
        {
            var cutoff = now - period;

            while (_timestamps.Count > 0 && _timestamps.Peek() <= cutoff)
            {
                _timestamps.Dequeue();
            }
        }

        internal TimeSpan GetDelay(DateTimeOffset now, TimeSpan period)
        {
            return _timestamps.Count == 0
                ? TimeSpan.Zero
                : _timestamps.Peek() + period - now;
        }

        internal void Record(DateTimeOffset now)
        {
            _timestamps.Enqueue(now);
        }
    }
}
