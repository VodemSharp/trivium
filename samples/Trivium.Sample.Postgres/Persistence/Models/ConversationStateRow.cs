namespace Trivium.Sample.Postgres.Persistence.Models;

internal sealed class ConversationStateRow
{
    public string Payload { get; init; } = string.Empty;
    public long Version { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
