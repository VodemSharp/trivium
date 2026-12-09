using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a change to the bot's own chat member status, equivalent to
/// <c>[UpdateHandler(UpdateKind.MyChatMember)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class MyChatMemberAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public MyChatMemberAttribute()
        : base(UpdateKind.MyChatMember)
    {
    }
}
