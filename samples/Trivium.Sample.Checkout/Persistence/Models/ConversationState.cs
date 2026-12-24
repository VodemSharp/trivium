namespace Trivium.Sample.Checkout.Persistence.Models;

/// <summary>One stored conversation state with its optimistic-concurrency version.</summary>
/// <typeparam name="T">The typed payload.</typeparam>
/// <param name="Payload">The decoded payload.</param>
/// <param name="Version">The current version; it increments on every write.</param>
/// <param name="CreatedAt">The instant the state was created.</param>
/// <param name="UpdatedAt">The instant the state was last written.</param>
internal sealed record ConversationState<T>(
    T Payload,
    long Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
