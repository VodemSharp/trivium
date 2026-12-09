using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a message sent by a guest bot, equivalent to <c>[UpdateHandler(UpdateKind.GuestMessage)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class GuestMessageAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The template of the guest message; omit it to make the handler the default route for this update kind.
    /// </param>
    public GuestMessageAttribute(string? text = null)
        : base(UpdateKind.GuestMessage, text)
    {
    }
}
