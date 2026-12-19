namespace Trivium.Updates;

/// <summary>The result of answering a chat join request query.</summary>
public enum ChatJoinRequestQueryResult
{
    /// <summary>Allows the user to join the chat.</summary>
    Approve,

    /// <summary>Disallows the user from joining the chat.</summary>
    Decline,

    /// <summary>Leaves the decision to other administrators.</summary>
    Queue
}
