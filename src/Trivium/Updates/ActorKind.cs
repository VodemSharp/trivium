namespace Trivium.Updates;

/// <summary>
/// Identifies the kind of entity that caused an update.
/// </summary>
public enum ActorKind
{
    /// <summary>The actor is a user.</summary>
    User,

    /// <summary>The actor is a chat, such as a channel or an anonymous group administrator.</summary>
    Chat
}
