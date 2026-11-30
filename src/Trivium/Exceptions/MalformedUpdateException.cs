namespace Trivium.Exceptions;

/// <summary>
/// Thrown when an update's declared kind does not match the payload it carries.
/// </summary>
public sealed class MalformedUpdateException : TriviumException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MalformedUpdateException"/> class.
    /// </summary>
    public MalformedUpdateException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MalformedUpdateException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public MalformedUpdateException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MalformedUpdateException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public MalformedUpdateException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
