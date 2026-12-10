namespace Trivium.Routing;

/// <summary>
/// The outcome of decoding a callback payload: the payload on success, or a typed failure the dispatcher can route to a
/// fallback. A default value is a failure with <see cref="CallbackDataDecodeFailure.Malformed"/>, so an uninitialized
/// result can never look successful.
/// </summary>
/// <typeparam name="T">The callback payload type.</typeparam>
public readonly struct CallbackDataDecodeResult<T>
    where T : class
{
    /// <summary>Initializes a new instance of the <see cref="CallbackDataDecodeResult{T}"/> structure.</summary>
    /// <param name="payload">The decoded payload, or <see langword="null"/> when decoding failed.</param>
    /// <param name="failure">The failure reason, or <see cref="CallbackDataDecodeFailure.None"/> on success.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="failure"/> is <see cref="CallbackDataDecodeFailure.None"/> and
    /// <paramref name="payload"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="failure"/> is not <see cref="CallbackDataDecodeFailure.None"/> and
    /// <paramref name="payload"/> is not <see langword="null"/>.
    /// </exception>
    public CallbackDataDecodeResult(T? payload, CallbackDataDecodeFailure failure)
    {
        if (failure == CallbackDataDecodeFailure.None)
        {
            ArgumentNullException.ThrowIfNull(payload);
        }
        else if (payload is not null)
        {
            throw new ArgumentException("A failed result cannot carry a payload.", nameof(payload));
        }

        Payload = payload;
        Failure = failure;
    }

    /// <summary>Gets a value indicating whether the payload was decoded.</summary>
    public bool Succeeded
    {
        get
        {
            return Failure == CallbackDataDecodeFailure.None;
        }
    }

    /// <summary>Gets the decoded payload, or <see langword="null"/> when decoding failed.</summary>
    public T? Payload { get; }

    /// <summary>
    /// Gets the reason decoding failed, or <see cref="CallbackDataDecodeFailure.None"/> when it succeeded.
    /// </summary>
    public CallbackDataDecodeFailure Failure { get; }
}
