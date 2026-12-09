using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for an edited message in a business account, equivalent to
/// <c>[UpdateHandler(UpdateKind.EditedBusinessMessage)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class EditedBusinessMessageAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The template of the edited business message; omit it to make the handler the default route for this update kind.
    /// </param>
    public EditedBusinessMessageAttribute(string? text = null)
        : base(UpdateKind.EditedBusinessMessage, text)
    {
    }
}
