using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a managed bot change, equivalent to <c>[UpdateHandler(UpdateKind.ManagedBot)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ManagedBotAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public ManagedBotAttribute()
        : base(UpdateKind.ManagedBot)
    {
    }
}
