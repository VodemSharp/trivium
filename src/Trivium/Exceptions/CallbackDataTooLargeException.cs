using System.Globalization;

namespace Trivium.Exceptions;

/// <summary>
/// Thrown when an encoded callback payload is longer than Telegram accepts.
/// </summary>
public sealed class CallbackDataTooLargeException : TriviumException
{
    /// <summary>The maximum encoded callback payload, in UTF-8 bytes.</summary>
    public const int MaxEncodedBytes = 64;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataTooLargeException"/> class.
    /// </summary>
    public CallbackDataTooLargeException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataTooLargeException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public CallbackDataTooLargeException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataTooLargeException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public CallbackDataTooLargeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataTooLargeException"/> class for an encoded payload that
    /// exceeded <see cref="MaxEncodedBytes"/>.
    /// </summary>
    /// <param name="encodedLength">The encoded payload length, in UTF-8 bytes.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="encodedLength"/> is negative.
    /// </exception>
    public CallbackDataTooLargeException(int encodedLength)
        : base(CreateMessage(encodedLength))
    {
        EncodedLength = encodedLength;
    }

    /// <summary>Gets the encoded payload length, in UTF-8 bytes.</summary>
    public int EncodedLength { get; }

    private static string CreateMessage(int encodedLength)
    {
        if (encodedLength < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(encodedLength),
                encodedLength,
                "An encoded length must not be negative.");
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"Callback data is {encodedLength} bytes; the maximum is {MaxEncodedBytes} bytes.");
    }
}
