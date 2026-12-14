using Trivium.Identifiers;

namespace Trivium.Deduplication;

/// <summary>
/// Coordinates delivery of one update across duplicates. Implementations must be safe for concurrent calls and must
/// scope update ids per bot. A backend outage degrades to duplicate deliveries, never to lost updates.
/// </summary>
public interface IUpdateDeduplicator
{
    /// <summary>Claims one delivery, or reports that the update is a duplicate or already in flight.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="updateId">The update identifier, scoped to the bot.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// <see cref="DeduplicationResult.Accepted"/> when the caller holds the lease, <see cref="DeduplicationResult.Duplicate"/> when the
    /// update completed inside the window, or <see cref="DeduplicationResult.InProgress"/> when another delivery is running.
    /// </returns>
    ValueTask<DeduplicationResult> TryBeginAsync(BotId botId, UpdateId updateId, CancellationToken ct);

    /// <summary>Marks an accepted update as completed and keeps it for the deduplication window.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="updateId">The update identifier, scoped to the bot.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when the entry is marked done.</returns>
    ValueTask CompleteAsync(BotId botId, UpdateId updateId, CancellationToken ct);

    /// <summary>Releases an accepted update so a retry is accepted instead of treated as a duplicate.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="updateId">The update identifier, scoped to the bot.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when the entry is removed.</returns>
    ValueTask AbandonAsync(BotId botId, UpdateId updateId, CancellationToken ct);
}
