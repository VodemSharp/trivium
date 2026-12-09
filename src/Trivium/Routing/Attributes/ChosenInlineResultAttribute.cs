using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for an inline query result the user chose, equivalent to
/// <c>[UpdateHandler(UpdateKind.ChosenInlineResult)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ChosenInlineResultAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public ChosenInlineResultAttribute()
        : base(UpdateKind.ChosenInlineResult)
    {
    }
}
