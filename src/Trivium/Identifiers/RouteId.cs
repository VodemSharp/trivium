using System.Globalization;

namespace Trivium.Identifiers;

/// <summary>
/// Identifies a route inside a generated route table. Route <c>0</c> is the first route in the table.
/// </summary>
public readonly record struct RouteId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RouteId"/> structure.
    /// </summary>
    /// <param name="value">The non-negative index of the route.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/> is negative.
    /// </exception>
    public RouteId(int value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A route id must not be negative.");
        }

        Value = value;
    }

    /// <summary>Gets the numeric identifier of the route.</summary>
    public int Value { get; }

    /// <summary>Converts a numeric value to a <see cref="RouteId"/>.</summary>
    /// <param name="value">The non-negative index.</param>
    /// <returns>A <see cref="RouteId"/> with the given value.</returns>
    public static explicit operator RouteId(int value)
    {
        return new RouteId(value);
    }

    /// <summary>Converts a <see cref="RouteId"/> to its numeric value.</summary>
    /// <param name="id">The identifier to convert.</param>
    /// <returns>The numeric value of <paramref name="id"/>.</returns>
    public static explicit operator int(RouteId id)
    {
        return id.Value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
