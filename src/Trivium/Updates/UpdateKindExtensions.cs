namespace Trivium.Updates;

internal static class UpdateKindExtensions
{
    internal static bool IsMessageKind(this UpdateKind kind)
    {
        return kind is UpdateKind.Message
            or UpdateKind.EditedMessage
            or UpdateKind.ChannelPost
            or UpdateKind.EditedChannelPost
            or UpdateKind.BusinessMessage
            or UpdateKind.EditedBusinessMessage
            or UpdateKind.GuestMessage;
    }
}
