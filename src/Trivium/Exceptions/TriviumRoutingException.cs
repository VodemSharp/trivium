namespace Trivium.Exceptions;

/// <summary>
/// Thrown when an update cannot be routed, or a route table is invalid.
/// </summary>
public sealed class TriviumRoutingException : TriviumException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumRoutingException"/> class.
    /// </summary>
    public TriviumRoutingException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumRoutingException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public TriviumRoutingException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumRoutingException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public TriviumRoutingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
