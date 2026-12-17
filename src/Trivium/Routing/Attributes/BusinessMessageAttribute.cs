using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a message in a business account, equivalent to
/// <c>[UpdateHandler(UpdateKind.BusinessMessage)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class BusinessMessageAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The template of the business message; omit it to make the handler the default route for this update kind.
    /// </param>
    public BusinessMessageAttribute(string? text = null)
        : base(UpdateKind.BusinessMessage, text)
    {
    }
}
