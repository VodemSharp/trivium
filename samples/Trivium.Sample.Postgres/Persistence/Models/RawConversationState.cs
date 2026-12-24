using System.Text.Json;

namespace Trivium.Sample.Postgres.Persistence.Models;

/// <summary>One stored conversation state whose payload stays a raw <see cref="JsonDocument"/>.</summary>
public sealed class RawConversationState : IDisposable
{
    /// <summary>Gets the raw JSON payload.</summary>
    public JsonDocument Payload { get; }

    /// <summary>Gets the current version; it increments on every write.</summary>
    public long Version { get; }

    /// <summary>Gets the instant the state was created.</summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>Gets the instant the state was last written.</summary>
    public DateTimeOffset UpdatedAt { get; }

    /// <summary>Initializes a raw state snapshot.</summary>
    /// <param name="payload">The raw JSON payload; the caller owns and disposes it.</param>
    /// <param name="version">The current version.</param>
    /// <param name="createdAt">The instant the state was created.</param>
    /// <param name="updatedAt">The instant the state was last written.</param>
    public RawConversationState(JsonDocument payload, long version, DateTimeOffset createdAt, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(payload);

        Payload = payload;
        Version = version;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Payload.Dispose();
    }
}
