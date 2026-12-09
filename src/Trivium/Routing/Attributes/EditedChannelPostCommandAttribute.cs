using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for an edited channel post, equivalent to <c>[UpdateHandler(UpdateKind.EditedChannelPost)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class EditedChannelPostCommandAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The template of the edited channel post; omit it to make the handler the default route for this update kind.
    /// </param>
    public EditedChannelPostCommandAttribute(string? text = null)
        : base(UpdateKind.EditedChannelPost, text)
    {
    }
}
