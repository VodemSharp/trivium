using System.Diagnostics.CodeAnalysis;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Payments;

namespace Trivium.Updates;

/// <summary>Queries and projections over <see cref="UpdateKind"/>.</summary>
public static class UpdateKindExtensions
{
    extension(UpdateKind kind)
    {
        /// <summary>Gets the payload type a kind delivers to a handler.</summary>
        /// <param name="payloadType">
        /// The payload type when the method returns <see langword="true"/>; otherwise <see langword="null"/>.
        /// </param>
        /// <returns>
        /// <see langword="true"/> for a kind this version recognizes; otherwise <see langword="false"/>. The generator
        /// mirrors this map when it types handler parameters.
        /// </returns>
        public bool TryGetPayloadType([NotNullWhen(true)] out Type? payloadType)
        {
            payloadType = kind switch
            {
                UpdateKind.Message
                    or UpdateKind.EditedMessage
                    or UpdateKind.ChannelPost
                    or UpdateKind.EditedChannelPost
                    or UpdateKind.BusinessMessage
                    or UpdateKind.EditedBusinessMessage
                    or UpdateKind.GuestMessage => typeof(Message),
                UpdateKind.CallbackQuery => typeof(CallbackQuery),
                UpdateKind.InlineQuery => typeof(InlineQuery),
                UpdateKind.ChosenInlineResult => typeof(ChosenInlineResult),
                UpdateKind.ShippingQuery => typeof(ShippingQuery),
                UpdateKind.PreCheckoutQuery => typeof(PreCheckoutQuery),
                UpdateKind.Poll => typeof(Poll),
                UpdateKind.PollAnswer => typeof(PollAnswer),
                UpdateKind.ChatMember or UpdateKind.MyChatMember => typeof(ChatMemberUpdated),
                UpdateKind.ChatJoinRequest => typeof(ChatJoinRequest),
                UpdateKind.BusinessConnection => typeof(BusinessConnection),
                UpdateKind.DeletedBusinessMessages => typeof(BusinessMessagesDeleted),
                UpdateKind.MessageReaction => typeof(MessageReactionUpdated),
                UpdateKind.MessageReactionCount => typeof(MessageReactionCountUpdated),
                UpdateKind.ChatBoost => typeof(ChatBoostUpdated),
                UpdateKind.RemovedChatBoost => typeof(ChatBoostRemoved),
                UpdateKind.PurchasedPaidMedia => typeof(PaidMediaPurchased),
                UpdateKind.ManagedBot => typeof(ManagedBotUpdated),
                UpdateKind.Subscription => typeof(BotSubscriptionUpdated),
                UpdateKind.StoppedMessageGeneration => typeof(MessageGenerationStopped),
                UpdateKind.WidgetQuery => typeof(WidgetQuery),
                UpdateKind.SharedWidgetQuery => typeof(SharedWidgetQuery),
                _ => null
            };

            return payloadType is not null;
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
    }
}
