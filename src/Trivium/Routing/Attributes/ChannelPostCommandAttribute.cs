using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a new channel post, equivalent to <c>[UpdateHandler(UpdateKind.ChannelPost)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ChannelPostCommandAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The template of the channel post; omit it to make the handler the default route for this update kind.
    /// </param>
    public ChannelPostCommandAttribute(string? text = null)
        : base(UpdateKind.ChannelPost, text)
    {
    }
}
