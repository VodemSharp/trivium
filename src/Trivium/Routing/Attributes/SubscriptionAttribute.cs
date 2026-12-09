using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a change to a user's payment subscription, equivalent to
/// <c>[UpdateHandler(UpdateKind.Subscription)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class SubscriptionAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public SubscriptionAttribute()
        : base(UpdateKind.Subscription)
    {
    }
}
