using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a purchase of paid media, equivalent to
/// <c>[UpdateHandler(UpdateKind.PurchasedPaidMedia)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class PurchasedPaidMediaAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public PurchasedPaidMediaAttribute()
        : base(UpdateKind.PurchasedPaidMedia)
    {
    }
}
