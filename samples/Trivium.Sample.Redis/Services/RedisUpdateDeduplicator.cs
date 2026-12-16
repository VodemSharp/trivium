using System.Globalization;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Trivium.Deduplication;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Sample.Redis.Services;

/// <summary>
/// Shared deduplication state over a Redis-compatible server. The key layout is
/// <c>trivium:deduplication:{bot_id}:{update_id}</c>; the lease and window come from
/// <see cref="DeduplicationOptions"/>.
/// </summary>
public sealed class RedisUpdateDeduplicator : IUpdateDeduplicator
{
    private const int MaxClaimAttempts = 3;
    private const string ProcessingValue = "processing";
    private const string CompletedValue = "completed";

    private readonly IDatabase _database;
    private readonly TimeSpan _lease;
    private readonly TimeSpan _window;

    /// <summary>Initializes the deduplicator.</summary>
    /// <param name="database">The Redis database.</param>
    /// <param name="options">The deduplication options.</param>
    public RedisUpdateDeduplicator(IDatabase database, IOptions<DeduplicationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(options);

        var value = options.Value;

        if (value.Lease <= TimeSpan.Zero)
        {
            throw new TriviumConfigurationException("The deduplication lease must be positive.");
        }

        if (value.Window <= TimeSpan.Zero)
        {
            throw new TriviumConfigurationException("The deduplication window must be positive.");
        }

        _database = database;
        _lease = value.Lease;
        _window = value.Window;
    }

    /// <inheritdoc />
    public async ValueTask<DeduplicationResult> TryBeginAsync(
        BotId botId,
        UpdateId updateId,
        CancellationToken ct)
    {
        var key = CreateKey(botId, updateId);

        for (var attempt = 0; attempt < MaxClaimAttempts; attempt++)
        {
            ct.ThrowIfCancellationRequested();

            var claimed = await _database.StringSetAsync(key, ProcessingValue, _lease, When.NotExists);

            if (claimed)
            {
                return DeduplicationResult.Accepted;
            }

            ct.ThrowIfCancellationRequested();

            var value = await _database.StringGetAsync(key);

            if (value.IsNullOrEmpty)
            {
                continue;
            }

            if (value == ProcessingValue)
            {
                return DeduplicationResult.InProgress;
            }

            if (value == CompletedValue)
            {
                return DeduplicationResult.Duplicate;
            }

            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Unexpected deduplication state '{value}'."));
        }

        throw new InvalidOperationException(
            string.Create(
                CultureInfo.InvariantCulture,
                $"The deduplication key kept disappearing while trying to claim it after {MaxClaimAttempts} attempts."));
    }

    /// <inheritdoc />
    public async ValueTask CompleteAsync(BotId botId, UpdateId updateId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var key = CreateKey(botId, updateId);

        await _database.StringSetAsync(key, CompletedValue, _window, When.Exists);
    }

    /// <inheritdoc />
    public async ValueTask AbandonAsync(BotId botId, UpdateId updateId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var key = CreateKey(botId, updateId);
        var value = await _database.StringGetAsync(key);

        ct.ThrowIfCancellationRequested();

        if (value == ProcessingValue)
        {
            await _database.KeyDeleteAsync(key);
        }
    }

    private static RedisKey CreateKey(BotId botId, UpdateId updateId)
    {
        return string.Create(
            CultureInfo.InvariantCulture,
            $"trivium:deduplication:{botId.Value}:{updateId.Value}");
    }
}
