namespace Trivium.Exceptions;

/// <summary>
/// The base type for framework-level failures raised by Trivium.
/// </summary>
public class TriviumException : Exception
{
    // ReSharper disable once MemberCanBeProtected.Global
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumException"/> class.
    /// </summary>
    public TriviumException()
    {
    }

    // ReSharper disable once MemberCanBeProtected.Global
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public TriviumException(string message)
        : base(message)
    {
    }

    // ReSharper disable once MemberCanBeProtected.Global
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumException"/> class with a message and an inner exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public TriviumException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
