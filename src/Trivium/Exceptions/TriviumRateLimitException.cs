namespace Trivium.Exceptions;

/// <summary>
/// Thrown when an outbound rate limiter rejects a Telegram request because its wait queue is full.
/// </summary>
public sealed class TriviumRateLimitException : TriviumException
{
    /// <summary>Initializes a new instance of the <see cref="TriviumRateLimitException"/> class.</summary>
    public TriviumRateLimitException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TriviumRateLimitException"/> class.</summary>
    /// <param name="message">The exception message.</param>
    public TriviumRateLimitException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TriviumRateLimitException"/> class.</summary>
    /// <param name="message">The exception message.</param>
    /// <param name="innerException">The inner exception.</param>
    public TriviumRateLimitException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
