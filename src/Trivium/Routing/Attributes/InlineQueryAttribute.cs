using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for an inline query, equivalent to <c>[UpdateHandler(UpdateKind.InlineQuery)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class InlineQueryAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The inline query template; omit it to make the handler the default route for this update kind.
    /// </param>
    public InlineQueryAttribute(string? text = null)
        : base(UpdateKind.InlineQuery, text)
    {
    }
}
