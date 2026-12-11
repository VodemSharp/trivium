using System.Globalization;
using Trivium.Routing;

namespace Trivium.Exceptions;

/// <summary>
/// Thrown when a generated handler cannot decode the callback data it received.
/// </summary>
public sealed class CallbackDataDecodeException : TriviumException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataDecodeException"/> class.
    /// </summary>
    public CallbackDataDecodeException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataDecodeException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public CallbackDataDecodeException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataDecodeException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public CallbackDataDecodeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CallbackDataDecodeException"/> class for a payload that could not be
    /// decoded.
    /// </summary>
    /// <param name="payloadType">The callback payload type the handler declares.</param>
    /// <param name="failure">The reason decoding failed.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="payloadType"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="failure"/> is <see cref="CallbackDataDecodeFailure.None"/>.
    /// </exception>
    public CallbackDataDecodeException(Type payloadType, CallbackDataDecodeFailure failure)
        : base(CreateMessage(payloadType, failure))
    {
        PayloadType = payloadType;
        Failure = failure;
    }

    /// <summary>Gets the callback payload type the handler declares, when the exception carries one.</summary>
    public Type? PayloadType { get; }

    /// <summary>
    /// Gets the reason decoding failed, or <see langword="null"/> when the exception does not carry a typed failure.
    /// </summary>
    public CallbackDataDecodeFailure? Failure { get; }

    private static string CreateMessage(Type payloadType, CallbackDataDecodeFailure failure)
    {
        ArgumentNullException.ThrowIfNull(payloadType);

        if (failure == CallbackDataDecodeFailure.None)
        {
            throw new ArgumentException("A decode exception must carry a failure reason.", nameof(failure));
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"The callback data for '{payloadType}' could not be decoded ({failure}).");
    }
}
