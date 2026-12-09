using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a shipping query, equivalent to <c>[UpdateHandler(UpdateKind.ShippingQuery)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ShippingQueryAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public ShippingQueryAttribute()
        : base(UpdateKind.ShippingQuery)
    {
    }
}
