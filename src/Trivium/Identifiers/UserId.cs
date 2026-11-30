using System.Globalization;

namespace Trivium.Identifiers;

/// <summary>
/// Identifies a Telegram user.
/// </summary>
public readonly record struct UserId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserId"/> structure.
    /// </summary>
    /// <param name="value">The positive numeric identifier of the user.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/> is not positive.
    /// </exception>
    public UserId(long value)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A user id must be positive.");
        }

        Value = value;
    }

    /// <summary>Gets the numeric identifier of the user.</summary>
    public long Value { get; }

    /// <summary>Converts a numeric value to a <see cref="UserId"/>.</summary>
    /// <param name="value">The positive numeric identifier.</param>
    /// <returns>A <see cref="UserId"/> with the given value.</returns>
    public static explicit operator UserId(long value)
    {
        return new UserId(value);
    }

    /// <summary>Converts a <see cref="UserId"/> to its numeric value.</summary>
    /// <param name="id">The identifier to convert.</param>
    /// <returns>The numeric value of <paramref name="id"/>.</returns>
    public static explicit operator long(UserId id)
    {
        return id.Value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
