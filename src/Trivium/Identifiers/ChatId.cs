using System.Globalization;

namespace Trivium.Identifiers;

/// <summary>
/// Identifies a Telegram chat. A private chat uses the user's own identifier, so it is positive; group, supergroup
/// and channel identifiers are negative.
/// </summary>
public readonly record struct ChatId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ChatId"/> structure.
    /// </summary>
    /// <param name="value">The non-zero numeric identifier of the chat.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/> is zero.
    /// </exception>
    public ChatId(long value)
    {
        if (value == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A chat id must not be zero.");
        }

        Value = value;
    }

    /// <summary>Gets the numeric identifier of the chat.</summary>
    public long Value { get; }

    /// <summary>Converts a numeric value to a <see cref="ChatId"/>.</summary>
    /// <param name="value">The non-zero numeric identifier.</param>
    /// <returns>A <see cref="ChatId"/> with the given value.</returns>
    public static explicit operator ChatId(long value)
    {
        return new ChatId(value);
    }

    /// <summary>Converts a <see cref="ChatId"/> to its numeric value.</summary>
    /// <param name="id">The identifier to convert.</param>
    /// <returns>The numeric value of <paramref name="id"/>.</returns>
    public static explicit operator long(ChatId id)
    {
        return id.Value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
