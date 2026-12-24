using System.Globalization;

namespace Trivium.Sample.Checkout.ValueObjects;

/// <summary>One digital pass offered by the sample checkout.</summary>
internal readonly record struct PassTier(
    string Id,
    string Name,
    int PriceInStars)
{
    internal string PriceText =>
        string.Create(CultureInfo.InvariantCulture, $"{PriceInStars} Stars");
}
