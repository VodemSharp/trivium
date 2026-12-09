using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a chat boost, equivalent to <c>[UpdateHandler(UpdateKind.ChatBoost)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ChatBoostAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public ChatBoostAttribute()
        : base(UpdateKind.ChatBoost)
    {
    }
}
