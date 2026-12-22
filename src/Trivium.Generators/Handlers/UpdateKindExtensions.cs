namespace Trivium.Generators.Handlers;

/// <summary>
/// The compile-time facts about each mirrored update kind: the convenience attribute that declares it and the Telegram
/// payload it delivers. Switches keep one source of truth, so a kind cannot be listed in one place and missed in the
/// other.
/// </summary>
internal static class UpdateKindExtensions
{
    private const string Message = "Telegram.Bot.Types.Message";

    internal const string UpdateHandlerAttribute = "Trivium.Routing.Attributes.UpdateHandlerAttribute";

    extension(UpdateKind kind)
    {
        internal string? GetAttributeName()
        {
            return kind switch
            {
                UpdateKind.Message => "Trivium.Routing.Attributes.MessageCommandAttribute",
                UpdateKind.EditedMessage => "Trivium.Routing.Attributes.EditedMessageCommandAttribute",
                UpdateKind.ChannelPost => "Trivium.Routing.Attributes.ChannelPostCommandAttribute",
                UpdateKind.EditedChannelPost => "Trivium.Routing.Attributes.EditedChannelPostCommandAttribute",
                UpdateKind.CallbackQuery => "Trivium.Routing.Attributes.CallbackQueryAttribute",
                UpdateKind.InlineQuery => "Trivium.Routing.Attributes.InlineQueryAttribute",
                UpdateKind.ChosenInlineResult => "Trivium.Routing.Attributes.ChosenInlineResultAttribute",
                UpdateKind.ShippingQuery => "Trivium.Routing.Attributes.ShippingQueryAttribute",
                UpdateKind.PreCheckoutQuery => "Trivium.Routing.Attributes.PreCheckoutQueryAttribute",
                UpdateKind.Poll => "Trivium.Routing.Attributes.PollAttribute",
                UpdateKind.PollAnswer => "Trivium.Routing.Attributes.PollAnswerAttribute",
                UpdateKind.ChatMember => "Trivium.Routing.Attributes.ChatMemberAttribute",
                UpdateKind.MyChatMember => "Trivium.Routing.Attributes.MyChatMemberAttribute",
                UpdateKind.ChatJoinRequest => "Trivium.Routing.Attributes.ChatJoinRequestAttribute",
                UpdateKind.BusinessConnection => "Trivium.Routing.Attributes.BusinessConnectionAttribute",
                UpdateKind.BusinessMessage => "Trivium.Routing.Attributes.BusinessMessageAttribute",
                UpdateKind.EditedBusinessMessage => "Trivium.Routing.Attributes.EditedBusinessMessageAttribute",
                UpdateKind.DeletedBusinessMessages => "Trivium.Routing.Attributes.DeletedBusinessMessagesAttribute",
                UpdateKind.MessageReaction => "Trivium.Routing.Attributes.MessageReactionAttribute",
                UpdateKind.MessageReactionCount => "Trivium.Routing.Attributes.MessageReactionCountAttribute",
                UpdateKind.ChatBoost => "Trivium.Routing.Attributes.ChatBoostAttribute",
                UpdateKind.RemovedChatBoost => "Trivium.Routing.Attributes.RemovedChatBoostAttribute",
                UpdateKind.PurchasedPaidMedia => "Trivium.Routing.Attributes.PurchasedPaidMediaAttribute",
                UpdateKind.GuestMessage => "Trivium.Routing.Attributes.GuestMessageAttribute",
                UpdateKind.ManagedBot => "Trivium.Routing.Attributes.ManagedBotAttribute",
                UpdateKind.Subscription => "Trivium.Routing.Attributes.SubscriptionAttribute",
                UpdateKind.StoppedMessageGeneration => "Trivium.Routing.Attributes.StoppedMessageGenerationAttribute",
                UpdateKind.WidgetQuery => "Trivium.Routing.Attributes.WidgetQueryAttribute",
                UpdateKind.SharedWidgetQuery => "Trivium.Routing.Attributes.SharedWidgetQueryAttribute",
                _ => null
            };
        }

        /// <summary>
        /// Gets a value indicating whether a command typed by a user can arrive as this kind. Channel posts are
        /// excluded, because the command menu does not advertise them.
        /// </summary>
        internal bool IsCommandKind()
        {
            return kind is UpdateKind.Message
                or UpdateKind.EditedMessage
                or UpdateKind.BusinessMessage
                or UpdateKind.EditedBusinessMessage;
        }

        internal bool IsMessageKind()
        {
            return kind is UpdateKind.Message
                or UpdateKind.EditedMessage
                or UpdateKind.ChannelPost
                or UpdateKind.EditedChannelPost
                or UpdateKind.BusinessMessage
                or UpdateKind.EditedBusinessMessage
                or UpdateKind.GuestMessage;
        }

        internal bool UsesColonSeparatedTemplate()
        {
            return kind is UpdateKind.CallbackQuery
                or UpdateKind.WidgetQuery
                or UpdateKind.SharedWidgetQuery;
        }

        /// <summary>
        /// Gets the <c>Update</c> property that carries the kind's payload, or <see langword="null"/> when the kind has
        /// none. The generator cannot reference Telegram.Bot, so the property name mirror is kept here.
        /// </summary>
        internal string? GetUpdatePropertyName()
        {
            return kind switch
            {
                UpdateKind.Message => "Message",
                UpdateKind.EditedMessage => "EditedMessage",
                UpdateKind.ChannelPost => "ChannelPost",
                UpdateKind.EditedChannelPost => "EditedChannelPost",
                UpdateKind.CallbackQuery => "CallbackQuery",
                UpdateKind.InlineQuery => "InlineQuery",
                UpdateKind.ChosenInlineResult => "ChosenInlineResult",
                UpdateKind.ShippingQuery => "ShippingQuery",
                UpdateKind.PreCheckoutQuery => "PreCheckoutQuery",
                UpdateKind.Poll => "Poll",
                UpdateKind.PollAnswer => "PollAnswer",
                UpdateKind.ChatMember => "ChatMember",
                UpdateKind.MyChatMember => "MyChatMember",
                UpdateKind.ChatJoinRequest => "ChatJoinRequest",
                UpdateKind.BusinessConnection => "BusinessConnection",
                UpdateKind.BusinessMessage => "BusinessMessage",
                UpdateKind.EditedBusinessMessage => "EditedBusinessMessage",
                UpdateKind.DeletedBusinessMessages => "DeletedBusinessMessages",
                UpdateKind.MessageReaction => "MessageReaction",
                UpdateKind.MessageReactionCount => "MessageReactionCount",
                UpdateKind.ChatBoost => "ChatBoost",
                UpdateKind.RemovedChatBoost => "RemovedChatBoost",
                UpdateKind.PurchasedPaidMedia => "PurchasedPaidMedia",
                UpdateKind.GuestMessage => "GuestMessage",
                UpdateKind.ManagedBot => "ManagedBot",
                UpdateKind.Subscription => "Subscription",
                UpdateKind.StoppedMessageGeneration => "StoppedMessageGeneration",
                UpdateKind.WidgetQuery => "WidgetQuery",
                UpdateKind.SharedWidgetQuery => "SharedWidgetQuery",
                _ => null
            };
        }

        internal string? GetPayloadTypeName()
        {
            return kind switch
            {
                UpdateKind.Message
                    or UpdateKind.EditedMessage
                    or UpdateKind.ChannelPost
                    or UpdateKind.EditedChannelPost
                    or UpdateKind.BusinessMessage
                    or UpdateKind.EditedBusinessMessage
                    or UpdateKind.GuestMessage => Message,
                UpdateKind.CallbackQuery => "Telegram.Bot.Types.CallbackQuery",
                UpdateKind.InlineQuery => "Telegram.Bot.Types.InlineQuery",
                UpdateKind.ChosenInlineResult => "Telegram.Bot.Types.ChosenInlineResult",
                UpdateKind.ShippingQuery => "Telegram.Bot.Types.Payments.ShippingQuery",
                UpdateKind.PreCheckoutQuery => "Telegram.Bot.Types.Payments.PreCheckoutQuery",
                UpdateKind.Poll => "Telegram.Bot.Types.Poll",
                UpdateKind.PollAnswer => "Telegram.Bot.Types.PollAnswer",
                UpdateKind.ChatMember or UpdateKind.MyChatMember => "Telegram.Bot.Types.ChatMemberUpdated",
                UpdateKind.ChatJoinRequest => "Telegram.Bot.Types.ChatJoinRequest",
                UpdateKind.BusinessConnection => "Telegram.Bot.Types.BusinessConnection",
                UpdateKind.DeletedBusinessMessages => "Telegram.Bot.Types.BusinessMessagesDeleted",
                UpdateKind.MessageReaction => "Telegram.Bot.Types.MessageReactionUpdated",
                UpdateKind.MessageReactionCount => "Telegram.Bot.Types.MessageReactionCountUpdated",
                UpdateKind.ChatBoost => "Telegram.Bot.Types.ChatBoostUpdated",
                UpdateKind.RemovedChatBoost => "Telegram.Bot.Types.ChatBoostRemoved",
                UpdateKind.PurchasedPaidMedia => "Telegram.Bot.Types.Payments.PaidMediaPurchased",
                UpdateKind.ManagedBot => "Telegram.Bot.Types.ManagedBotUpdated",
                UpdateKind.Subscription => "Telegram.Bot.Types.BotSubscriptionUpdated",
                UpdateKind.StoppedMessageGeneration => "Telegram.Bot.Types.MessageGenerationStopped",
                UpdateKind.WidgetQuery => "Telegram.Bot.Types.WidgetQuery",
                UpdateKind.SharedWidgetQuery => "Telegram.Bot.Types.SharedWidgetQuery",
                _ => null
            };
        }
    }
}
