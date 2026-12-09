using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a removed chat boost, equivalent to <c>[UpdateHandler(UpdateKind.RemovedChatBoost)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class RemovedChatBoostAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public RemovedChatBoostAttribute()
        : base(UpdateKind.RemovedChatBoost)
    {
    }
}
