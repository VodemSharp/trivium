using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a callback query, equivalent to <c>[UpdateHandler(UpdateKind.CallbackQuery)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class CallbackQueryAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="text">
    /// The <c>:</c>-separated callback data template; omit it to make the handler the default route for this update
    /// kind.
    /// </param>
    public CallbackQueryAttribute(string? text = null)
        : base(UpdateKind.CallbackQuery, text)
    {
    }
}
