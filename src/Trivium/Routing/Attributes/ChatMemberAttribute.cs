using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a chat member status change, equivalent to <c>[UpdateHandler(UpdateKind.ChatMember)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ChatMemberAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public ChatMemberAttribute()
        : base(UpdateKind.ChatMember)
    {
    }
}
