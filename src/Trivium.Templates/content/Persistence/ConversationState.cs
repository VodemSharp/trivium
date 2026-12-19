namespace Trivium.Bot.Template.Persistence;

/// <summary>One stored conversation state with its optimistic-concurrency version.</summary>
public sealed record ConversationState(
    string Payload,
    long Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
