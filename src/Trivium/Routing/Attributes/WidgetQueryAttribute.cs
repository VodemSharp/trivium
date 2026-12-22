using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a query from an HTML widget, equivalent to
/// <c>[UpdateHandler(UpdateKind.WidgetQuery)]</c> without a template.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class WidgetQueryAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The <c>:</c>-separated widget query data template; omit it to make the handler the default route for this update
    /// kind.
    /// </param>
    public WidgetQueryAttribute(string? text = null)
        : base(UpdateKind.WidgetQuery, text)
    {
    }
}
