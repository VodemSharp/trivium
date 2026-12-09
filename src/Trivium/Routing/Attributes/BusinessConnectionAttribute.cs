using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a business connection change, equivalent to
/// <c>[UpdateHandler(UpdateKind.BusinessConnection)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class BusinessConnectionAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public BusinessConnectionAttribute()
        : base(UpdateKind.BusinessConnection)
    {
    }
}
