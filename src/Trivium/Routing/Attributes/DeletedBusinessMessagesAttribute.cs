using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares a handler for messages deleted from a business account, equivalent to
/// <c>[UpdateHandler(UpdateKind.DeletedBusinessMessages)]</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class DeletedBusinessMessagesAttribute : UpdateHandlerAttribute
{
    /// <summary>Initializes the attribute.</summary>
    public DeletedBusinessMessagesAttribute()
        : base(UpdateKind.DeletedBusinessMessages)
    {
    }
}
