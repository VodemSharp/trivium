using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for an edited message, equivalent to <c>[UpdateHandler(UpdateKind.EditedMessage)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class EditedMessageCommandAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The template of the edited message; omit it to make the handler the default route for this update kind.
    /// </param>
    public EditedMessageCommandAttribute(string? text = null)
        : base(UpdateKind.EditedMessage, text)
    {
    }
}
