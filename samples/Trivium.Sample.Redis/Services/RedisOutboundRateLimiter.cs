using System.Globalization;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Trivium.Exceptions;
using Trivium.Hosting.RateLimiting;
using Trivium.Identifiers;
using Trivium.RateLimiting;

namespace Trivium.Sample.Redis.Services;

/// <summary>
/// Shared outbound rate limiting over a Redis-compatible server. The key layout is
/// <c>trivium:rate_limit:{bot_id}:aggregate</c> and <c>trivium:rate_limit:{bot_id}:chat:{chat_key}</c>; the hash tag
/// keeps the two keys in the same Redis cluster slot so one Lua script can reserve both atomically.
/// </summary>
public sealed class RedisOutboundRateLimiter : IOutboundRateLimiter
{
    private const string Script = """
        local now = tonumber(ARGV[1])
        local member = ARGV[2]
        local keyCount = #KEYS
        local blocked = false
        local retryAfter = 0

        for index = 1, keyCount do
            local limit = tonumber(ARGV[3 + (index - 1) * 2])
            local window = tonumber(ARGV[4 + (index - 1) * 2])
            local cutoff = now - window
            redis.call('ZREMRANGEBYSCORE', KEYS[index], '-inf', cutoff)
            local count = redis.call('ZCARD', KEYS[index])
            if count >= limit then
                blocked = true
                local oldest = redis.call('ZRANGE', KEYS[index], 0, 0, 'WITHSCORES')
                local wait = window
                if oldest and oldest[2] then
                    wait = tonumber(oldest[2]) + window - now
                    if wait < 0 then wait = 0 end
                end
                if wait > retryAfter then retryAfter = wait end
            end
        end

        if blocked then
            return -math.max(math.floor(retryAfter), 1)
        end

        for index = 1, keyCount do
            local window = tonumber(ARGV[4 + (index - 1) * 2])
            redis.call('ZADD', KEYS[index], now, member)
            redis.call('PEXPIRE', KEYS[index], window + 1000)
        end

        return 0
        """;

    private readonly IDatabase _database;
    private readonly OutboundRateLimitOptions _options;
    private readonly TimeProvider _timeProvider;
    private int _waiting;

    /// <summary>Initializes the shared outbound rate limiter.</summary>
    /// <param name="database">The Redis database.</param>
    /// <param name="options">The Telegram-aware limit options.</param>
    /// <param name="timeProvider">The clock; defaults to <see cref="TimeProvider.System"/>.</param>
    public RedisOutboundRateLimiter(
        IDatabase database,
        IOptions<OutboundRateLimitOptions> options,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(options);

        var value = options.Value;

        ValidateLimit(value.AggregateLimit, "aggregate limit");
        ValidatePeriod(value.AggregatePeriod, "aggregate period");
        ValidateLimit(value.PrivateChatLimit, "private chat limit");
        ValidatePeriod(value.PrivateChatPeriod, "private chat period");
        ValidateLimit(value.GroupLimit, "group limit");
        ValidatePeriod(value.GroupPeriod, "group period");

        if (value.QueueLimit < 0)
        {
            throw new TriviumConfigurationException("The outbound rate limit queue limit must not be negative.");
        }

        _database = database;
        _options = new OutboundRateLimitOptions
        {
            AggregateLimit = value.AggregateLimit,
            AggregatePeriod = value.AggregatePeriod,
            PrivateChatLimit = value.PrivateChatLimit,
            PrivateChatPeriod = value.PrivateChatPeriod,
            GroupLimit = value.GroupLimit,
            GroupPeriod = value.GroupPeriod,
            QueueLimit = value.QueueLimit,
            ChatCapacity = value.ChatCapacity
        };

        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <inheritdoc />
    public async ValueTask<OutboundRateLimitResult> AcquireAsync(OutboundRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        var waiting = false;

        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                var acquired = await TryAcquireAsync(request, ct);

                if (acquired.Acquired)
                {
                    return OutboundRateLimitResult.Acquired;
                }

                if (!waiting)
                {
                    var count = Interlocked.Increment(ref _waiting);

                    if (count > _options.QueueLimit)
                    {
                        Interlocked.Decrement(ref _waiting);

                        return OutboundRateLimitResult.Rejected;
                    }

                    waiting = true;
                }

                var delay = TimeSpan.FromMilliseconds(Math.Max(acquired.WaitMilliseconds, 1));
                await Task.Delay(delay, _timeProvider, ct);
            }
        }
        finally
        {
            if (waiting)
            {
                Interlocked.Decrement(ref _waiting);
            }
        }
    }

    private static void ValidateLimit(int value, string name)
    {
        if (value <= 0)
        {
            throw new TriviumConfigurationException($"The outbound rate limit {name} must be positive.");
        }
    }

    private static void ValidatePeriod(TimeSpan value, string name)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new TriviumConfigurationException($"The outbound rate limit {name} must be positive.");
        }
    }

    private static RedisKey CreateAggregateKey(BotId botId)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"trivium:rate_limit:{{{botId.Value}}}:aggregate");
    }

    private static RedisKey CreateChatKey(BotId botId, string chatKey)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"trivium:rate_limit:{{{botId.Value}}}:chat:{chatKey}");
    }

    private async ValueTask<RedisAcquireResult> TryAcquireAsync(OutboundRequest request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var now = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        var member = string.Create(CultureInfo.InvariantCulture, $"{now}:{Guid.NewGuid():N}");
        var chatKey = request.ChatKey;
        var keys = new List<RedisKey>(2)
        {
            CreateAggregateKey(request.BotId)
        };

        var values = new List<RedisValue>(8)
        {
            now,
            member,
            _options.AggregateLimit,
            ToMilliseconds(_options.AggregatePeriod)
        };

        if (chatKey is not null)
        {
            keys.Add(CreateChatKey(request.BotId, chatKey));
            values.Add(request.IsGroup ? _options.GroupLimit : _options.PrivateChatLimit);
            values.Add(ToMilliseconds(request.IsGroup ? _options.GroupPeriod : _options.PrivateChatPeriod));
        }

        var keyArray = keys.ToArray();
        var valueArray = values.ToArray();
        var result = await _database.ScriptEvaluateAsync(Script, keyArray, valueArray);
        ct.ThrowIfCancellationRequested();
        var code = (long)result;

        return code == 0
            ? new RedisAcquireResult(true, 0)
            : new RedisAcquireResult(false, -code);
    }

    private static long ToMilliseconds(TimeSpan duration)
    {
        return (long)Math.Ceiling(duration.TotalMilliseconds);
    }

    private readonly record struct RedisAcquireResult(bool Acquired, long WaitMilliseconds);
}
