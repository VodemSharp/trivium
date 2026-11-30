using System.Globalization;

namespace Trivium.Identifiers;

/// <summary>
/// Identifies a message inside a chat. The Bot API uses <c>0</c> for ephemeral messages and for messages the server
/// scheduled instead of sending immediately.
/// </summary>
public readonly record struct MessageId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MessageId"/> structure.
    /// </summary>
    /// <param name="value">The non-negative numeric identifier of the message.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/> is negative.
    /// </exception>
    public MessageId(int value)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "A message id must not be negative.");
        }

        Value = value;
    }

    /// <summary>Gets the numeric identifier of the message.</summary>
    public int Value { get; }

    /// <summary>Converts a numeric value to a <see cref="MessageId"/>.</summary>
    /// <param name="value">The non-negative numeric identifier.</param>
    /// <returns>A <see cref="MessageId"/> with the given value.</returns>
    public static explicit operator MessageId(int value)
    {
        return new MessageId(value);
    }

    /// <summary>Converts a <see cref="MessageId"/> to its numeric value.</summary>
    /// <param name="id">The identifier to convert.</param>
    /// <returns>The numeric value of <paramref name="id"/>.</returns>
    public static explicit operator int(MessageId id)
    {
        return id.Value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
