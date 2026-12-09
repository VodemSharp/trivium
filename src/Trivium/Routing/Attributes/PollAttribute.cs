using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for a poll state update, equivalent to <c>[UpdateHandler(UpdateKind.Poll)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class PollAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public PollAttribute()
        : base(UpdateKind.Poll)
    {
    }
}
