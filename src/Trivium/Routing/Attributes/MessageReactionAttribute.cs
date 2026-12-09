using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a message reaction change, equivalent to <c>[UpdateHandler(UpdateKind.MessageReaction)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class MessageReactionAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public MessageReactionAttribute()
        : base(UpdateKind.MessageReaction)
    {
    }
}
