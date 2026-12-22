using Telegram.Bot.Types.Enums;

namespace Trivium.Updates;

/// <summary>
/// Maps Telegram.Bot update types to <see cref="UpdateKind"/> values.
/// </summary>
public static class UpdateTypeExtensions
{
    /// <summary>
    /// Maps a Telegram.Bot <see cref="UpdateType"/> to its <see cref="UpdateKind"/>.
    /// </summary>
    /// <param name="type">The Telegram.Bot update type.</param>
    /// <returns>
    /// The matching <see cref="UpdateKind"/>, or <see cref="UpdateKind.Unknown"/> when the update type has no mapping.
    /// </returns>
    public static UpdateKind ToUpdateKind(this UpdateType type)
    {
        return type switch
        {
            UpdateType.Message => UpdateKind.Message,
            UpdateType.EditedMessage => UpdateKind.EditedMessage,
            UpdateType.ChannelPost => UpdateKind.ChannelPost,
            UpdateType.EditedChannelPost => UpdateKind.EditedChannelPost,
            UpdateType.CallbackQuery => UpdateKind.CallbackQuery,
            UpdateType.InlineQuery => UpdateKind.InlineQuery,
            UpdateType.ChosenInlineResult => UpdateKind.ChosenInlineResult,
            UpdateType.ShippingQuery => UpdateKind.ShippingQuery,
            UpdateType.PreCheckoutQuery => UpdateKind.PreCheckoutQuery,
            UpdateType.Poll => UpdateKind.Poll,
            UpdateType.PollAnswer => UpdateKind.PollAnswer,
            UpdateType.ChatMember => UpdateKind.ChatMember,
            UpdateType.MyChatMember => UpdateKind.MyChatMember,
            UpdateType.ChatJoinRequest => UpdateKind.ChatJoinRequest,
            UpdateType.BusinessConnection => UpdateKind.BusinessConnection,
            UpdateType.BusinessMessage => UpdateKind.BusinessMessage,
            UpdateType.EditedBusinessMessage => UpdateKind.EditedBusinessMessage,
            UpdateType.DeletedBusinessMessages => UpdateKind.DeletedBusinessMessages,
            UpdateType.MessageReaction => UpdateKind.MessageReaction,
            UpdateType.MessageReactionCount => UpdateKind.MessageReactionCount,
            UpdateType.ChatBoost => UpdateKind.ChatBoost,
            UpdateType.RemovedChatBoost => UpdateKind.RemovedChatBoost,
            UpdateType.PurchasedPaidMedia => UpdateKind.PurchasedPaidMedia,
            UpdateType.GuestMessage => UpdateKind.GuestMessage,
            UpdateType.ManagedBot => UpdateKind.ManagedBot,
            UpdateType.Subscription => UpdateKind.Subscription,
            UpdateType.StoppedMessageGeneration => UpdateKind.StoppedMessageGeneration,
            UpdateType.WidgetQuery => UpdateKind.WidgetQuery,
            UpdateType.SharedWidgetQuery => UpdateKind.SharedWidgetQuery,
            _ => UpdateKind.Unknown
        };
    }
}
