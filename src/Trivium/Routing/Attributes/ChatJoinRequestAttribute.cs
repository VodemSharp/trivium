using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a request to join a chat, equivalent to <c>[UpdateHandler(UpdateKind.ChatJoinRequest)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ChatJoinRequestAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public ChatJoinRequestAttribute()
        : base(UpdateKind.ChatJoinRequest)
    {
    }
}
