using System.Globalization;

namespace Trivium.Identifiers;

/// <summary>
/// Identifies an update for one bot. Update ids are scoped per bot and never global; Telegram starts them at a
/// positive number and increases them sequentially.
/// </summary>
public readonly record struct UpdateId
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateId"/> structure.
    /// </summary>
    /// <param name="value">The positive numeric identifier of the update.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="value"/> is not positive.
    /// </exception>
    public UpdateId(int value)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "An update id must be positive.");
        }

        Value = value;
    }

    /// <summary>Gets the numeric identifier of the update.</summary>
    public int Value { get; }

    /// <summary>Converts a numeric value to an <see cref="UpdateId"/>.</summary>
    /// <param name="value">The positive numeric identifier.</param>
    /// <returns>An <see cref="UpdateId"/> with the given value.</returns>
    public static explicit operator UpdateId(int value)
    {
        return new UpdateId(value);
    }

    /// <summary>Converts an <see cref="UpdateId"/> to its numeric value.</summary>
    /// <param name="id">The identifier to convert.</param>
    /// <returns>The numeric value of <paramref name="id"/>.</returns>
    public static explicit operator int(UpdateId id)
    {
        return id.Value;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return Value.ToString(CultureInfo.InvariantCulture);
    }
}
