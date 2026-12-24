using System.Globalization;

namespace Trivium.Sample.Checkout.ValueObjects;

/// <summary>A selectable pass start date with its booking-window and formatting rules.</summary>
/// <param name="Value">The calendar date.</param>
internal readonly record struct PassStartDate(DateOnly Value)
{
    private const int BookingWindowDays = 60;
    private const string IsoFormat = "yyyy-MM-dd";

    internal static PassStartDate GetToday(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        var now = timeProvider.GetUtcNow();

        return new PassStartDate(DateOnly.FromDateTime(now.UtcDateTime));
    }

    internal static PassStartDate GetLastSelectable(TimeProvider timeProvider)
    {
        var today = GetToday(timeProvider);

        return new PassStartDate(today.Value.AddDays(BookingWindowDays));
    }

    internal static bool TryParse(string? value, out PassStartDate date)
    {
        if (DateOnly.TryParseExact(
                value,
                IsoFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            date = new PassStartDate(parsed);
            return true;
        }

        date = default;
        return false;
    }

    internal string ToIso()
    {
        return Value.ToString(IsoFormat, CultureInfo.InvariantCulture);
    }

    internal string Format()
    {
        const string displayFormat = "d MMM";

        return Value.ToString(displayFormat, CultureInfo.InvariantCulture);
    }

    internal bool IsSelectable(TimeProvider timeProvider)
    {
        var today = GetToday(timeProvider);

        return Value >= today.Value && Value <= today.Value.AddDays(BookingWindowDays);
    }
}
