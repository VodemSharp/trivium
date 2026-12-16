namespace Trivium.Exceptions;

// ReSharper disable once UnusedType.Global
/// <summary>
/// Thrown when a guard fails in a way that is not an ordinary denial.
/// </summary>
public sealed class TriviumGuardException : TriviumException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumGuardException"/> class.
    /// </summary>
    public TriviumGuardException()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumGuardException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    public TriviumGuardException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="TriviumGuardException"/> class with a message and an inner
    /// exception.
    /// </summary>
    /// <param name="message">The message that describes the failure.</param>
    /// <param name="innerException">The exception that caused the failure.</param>
    public TriviumGuardException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
