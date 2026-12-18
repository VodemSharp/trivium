namespace Trivium.Sample.Business.Services;

/// <summary>In-memory state the business sample records from incoming updates.</summary>
public sealed class BusinessConnectionState
{
    /// <summary>Gets a value indicating whether the last business connection is enabled.</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>Gets the message identifiers from the last deleted business messages update.</summary>
    public IReadOnlyList<int> LastDeletedMessageIds { get; private set; } = [];

    /// <summary>Gets the number of reactions in the last message reaction update.</summary>
    public int LastReactionCount { get; private set; }

    /// <summary>Gets the payload from the last purchased paid media update.</summary>
    public string? LastPaidMediaPayload { get; private set; }

    /// <summary>Records the latest business connection state.</summary>
    /// <param name="isEnabled">Whether the connection is enabled.</param>
    public void RecordConnection(bool isEnabled)
    {
        IsEnabled = isEnabled;
    }

    /// <summary>Records the message identifiers from a deleted business messages update.</summary>
    /// <param name="messageIds">The deleted message identifiers.</param>
    public void RecordDeletedMessages(IEnumerable<int> messageIds)
    {
        ArgumentNullException.ThrowIfNull(messageIds);

        LastDeletedMessageIds = [.. messageIds];
    }

    /// <summary>Records the number of reactions from a message reaction update.</summary>
    /// <param name="count">The number of reactions.</param>
    public void RecordReactions(int count)
    {
        LastReactionCount = count;
    }

    /// <summary>Records the payload from a purchased paid media update.</summary>
    /// <param name="payload">The paid media payload.</param>
    public void RecordPaidMediaPayload(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        LastPaidMediaPayload = payload;
    }
}
