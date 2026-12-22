using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a query from a forwarded shared widget, equivalent to
/// <c>[UpdateHandler(UpdateKind.SharedWidgetQuery)]</c> without a template.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class SharedWidgetQueryAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The <c>:</c>-separated widget query data template; omit it to make the handler the default route for this update
    /// kind.
    /// </param>
    public SharedWidgetQueryAttribute(string? text = null)
        : base(UpdateKind.SharedWidgetQuery, text)
    {
    }
}
