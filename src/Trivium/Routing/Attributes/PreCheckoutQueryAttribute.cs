using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a pre-checkout query, equivalent to <c>[UpdateHandler(UpdateKind.PreCheckoutQuery)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class PreCheckoutQueryAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public PreCheckoutQueryAttribute()
        : base(UpdateKind.PreCheckoutQuery)
    {
    }
}
