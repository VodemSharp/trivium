using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a request to stop generating a message, equivalent to
/// <c>[UpdateHandler(UpdateKind.StoppedMessageGeneration)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class StoppedMessageGenerationAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public StoppedMessageGenerationAttribute()
        : base(UpdateKind.StoppedMessageGeneration)
    {
    }
}
