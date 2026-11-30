namespace Trivium.Exceptions;

/// <summary>
/// Thrown when Trivium configuration is missing, invalid or inconsistent.
/// </summary>
public sealed class TriviumConfigurationException : TriviumException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumConfigurationException"/> class.
    /// </summary>
    public TriviumConfigurationException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumConfigurationException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public TriviumConfigurationException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumConfigurationException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public TriviumConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
