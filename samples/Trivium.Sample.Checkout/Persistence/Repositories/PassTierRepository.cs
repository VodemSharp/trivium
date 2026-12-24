using Trivium.Sample.Checkout.ValueObjects;

namespace Trivium.Sample.Checkout.Persistence.Repositories;

/// <summary>In-memory pass tier repository for the sample checkout.</summary>
internal sealed class PassTierRepository
{
    private readonly PassTier[] _tiers =
    [
        new("day", "Day Pass", 5),
        new("week", "Week Pass", 12),
        new("month", "Month Pass", 25)
    ];

    internal Task<IReadOnlyList<PassTier>> ListAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.FromResult<IReadOnlyList<PassTier>>(_tiers);
    }

    internal Task<PassTier?> FindAsync(string? id, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var index = Array.FindIndex(_tiers, tier => string.Equals(tier.Id, id, StringComparison.Ordinal));
        var matchedTier = index >= 0 ? _tiers[index] : (PassTier?)null;

        return Task.FromResult(matchedTier);
    }
}
