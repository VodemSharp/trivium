namespace Trivium.Exceptions;

/// <summary>
/// Thrown when a handler cannot be invoked for a matched route.
/// </summary>
public sealed class TriviumInvocationException : TriviumException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumInvocationException"/> class.
    /// </summary>
    public TriviumInvocationException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumInvocationException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public TriviumInvocationException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumInvocationException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public TriviumInvocationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
