using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for an answer to a poll, equivalent to <c>[UpdateHandler(UpdateKind.PollAnswer)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class PollAnswerAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public PollAnswerAttribute()
        : base(UpdateKind.PollAnswer)
    {
    }
}
