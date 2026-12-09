using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a change to aggregate message reaction counts, equivalent to
/// <c>[UpdateHandler(UpdateKind.MessageReactionCount)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class MessageReactionCountAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public MessageReactionCountAttribute()
        : base(UpdateKind.MessageReactionCount)
    {
    }
}
