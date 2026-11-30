using System.Globalization;

namespace Trivium.Identifiers;

/// <summary>
/// Identifies a Telegram bot by the numeric prefix of its token.
/// </summary>
public readonly record struct BotId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BotId"/> structure.
    /// </summary>
    /// <param name="value">The positive numeric identifier of the bot.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/> is not positive.
    /// </exception>
    public BotId(long value)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A bot id must be positive.");
        }

        Value = value;
    }

    /// <summary>Gets the numeric identifier of the bot.</summary>
    public long Value { get; }

    /// <summary>Converts a numeric value to a <see cref="BotId"/>.</summary>
    /// <param name="value">The positive numeric identifier.</param>
    /// <returns>A <see cref="BotId"/> with the given value.</returns>
    public static explicit operator BotId(long value)
    {
        return new BotId(value);
    }

    /// <summary>Converts a <see cref="BotId"/> to its numeric value.</summary>
    /// <param name="id">The identifier to convert.</param>
    /// <returns>The numeric value of <paramref name="id"/>.</returns>
    public static explicit operator long(BotId id)
    {
        return id.Value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
