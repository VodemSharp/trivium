using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a new message, equivalent to <c>[UpdateHandler(UpdateKind.Message)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class MessageCommandAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The message template; omit it to make the handler the default route for this update kind.
    /// </param>
    public MessageCommandAttribute(string? text = null)
        : base(UpdateKind.Message, text)
    {
    }
}
