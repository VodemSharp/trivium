using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Telegram.Bot.Types;
using Trivium.Exceptions;
using Trivium.Identifiers;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Updates;

/// <summary>
/// Resolves the actor and chat of an update. Internal: the public seam is <see cref="UpdateEnvelope.Create"/>.
/// </summary>
internal static class UpdateResolver
{
    internal static UpdateResolution Resolve(Update update, UpdateKind kind)
    {
        return kind switch
        {
            UpdateKind.Message
                or UpdateKind.EditedMessage
                or UpdateKind.ChannelPost
                or UpdateKind.EditedChannelPost
                or UpdateKind.BusinessMessage
                or UpdateKind.EditedBusinessMessage
                or UpdateKind.GuestMessage => ResolveMessage(update, kind),
            UpdateKind.CallbackQuery => ResolveCallback(update, kind),
            UpdateKind.InlineQuery => ResolveInlineQuery(update, kind),
            UpdateKind.ChosenInlineResult => ResolveChosenInlineResult(update, kind),
            UpdateKind.ShippingQuery => ResolveShippingQuery(update, kind),
            UpdateKind.PreCheckoutQuery => ResolvePreCheckoutQuery(update, kind),
            UpdateKind.PollAnswer => ResolvePollAnswer(update, kind),
            UpdateKind.ChatMember => ResolveChatMember(update, kind),
            UpdateKind.MyChatMember => ResolveMyChatMember(update, kind),
            UpdateKind.ChatJoinRequest => ResolveChatJoinRequest(update, kind),
            UpdateKind.BusinessConnection => ResolveBusinessConnection(update, kind),
            UpdateKind.DeletedBusinessMessages => ResolveDeletedBusinessMessages(update, kind),
            UpdateKind.MessageReaction => ResolveMessageReaction(update, kind),
            UpdateKind.MessageReactionCount => ResolveMessageReactionCount(update, kind),
            UpdateKind.ChatBoost => ResolveChatBoost(update, kind),
            UpdateKind.RemovedChatBoost => ResolveRemovedChatBoost(update, kind),
            UpdateKind.PurchasedPaidMedia => ResolvePurchasedPaidMedia(update, kind),
            UpdateKind.ManagedBot => ResolveManagedBot(update, kind),
            UpdateKind.Subscription => ResolveSubscription(update, kind),
            UpdateKind.StoppedMessageGeneration => ResolveStoppedMessageGeneration(update, kind),
            UpdateKind.WidgetQuery => ResolveWidgetQuery(update, kind),
            UpdateKind.SharedWidgetQuery => ResolveSharedWidgetQuery(update, kind),
            _ => default
        };
    }

    internal static UpdateId ResolveUpdateId(Update update)
    {
        if (update.Id <= 0)
        {
            throw new MalformedUpdateException(
                string.Create(CultureInfo.InvariantCulture, $"The update carries invalid id {update.Id}."));
        }

        return new UpdateId(update.Id);
    }

    internal static string? ResolveText(Update update, UpdateKind kind)
    {
        if (!kind.IsMessageKind())
        {
            return kind switch
            {
                UpdateKind.CallbackQuery => update.CallbackQuery?.Data,
                UpdateKind.InlineQuery => update.InlineQuery?.Query,
                UpdateKind.WidgetQuery => update.WidgetQuery?.Data,
                UpdateKind.SharedWidgetQuery => update.SharedWidgetQuery?.Data,
                _ => null
            };
        }

        return TryFindMessage(update, kind, out var message) ? message.Text : null;
    }

    internal static bool TryFindMessage(
        Update update,
        UpdateKind kind,
        [MaybeNullWhen(false)] out Message message)
    {
        message = kind switch
        {
            UpdateKind.Message => update.Message,
            UpdateKind.EditedMessage => update.EditedMessage,
            UpdateKind.ChannelPost => update.ChannelPost,
            UpdateKind.EditedChannelPost => update.EditedChannelPost,
            UpdateKind.BusinessMessage => update.BusinessMessage,
            UpdateKind.EditedBusinessMessage => update.EditedBusinessMessage,
            UpdateKind.GuestMessage => update.GuestMessage,
            UpdateKind.CallbackQuery => update.CallbackQuery?.Message,
            _ => null
        };

        return message is not null;
    }

    private static Message ResolveMessagePayload(Update update, UpdateKind kind)
    {
        return TryFindMessage(update, kind, out var message)
            ? message
            : throw CreateMissingPayloadException(update, kind);
    }

    private static UpdateResolution ResolveMessage(Update update, UpdateKind kind)
    {
        var message = ResolveMessagePayload(update, kind);

        return new UpdateResolution(ResolveMessageActor(message), message.Chat);
    }

    private static UpdateResolution ResolveCallback(Update update, UpdateKind kind)
    {
        var callback = update.CallbackQuery ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(callback.From), callback.Message?.Chat);
    }

    private static UpdateResolution ResolveInlineQuery(Update update, UpdateKind kind)
    {
        var inline = update.InlineQuery ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(inline.From), null);
    }

    private static UpdateResolution ResolveChosenInlineResult(Update update, UpdateKind kind)
    {
        var chosen = update.ChosenInlineResult ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(chosen.From), null);
    }

    private static UpdateResolution ResolveShippingQuery(Update update, UpdateKind kind)
    {
        var shipping = update.ShippingQuery ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(shipping.From), null);
    }

    private static UpdateResolution ResolvePreCheckoutQuery(Update update, UpdateKind kind)
    {
        var checkout = update.PreCheckoutQuery ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(checkout.From), null);
    }

    private static UpdateResolution ResolvePollAnswer(Update update, UpdateKind kind)
    {
        var answer = update.PollAnswer ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(ResolveExclusiveActor(answer.User, answer.VoterChat, update, kind), null);
    }

    private static UpdateResolution ResolveChatMember(Update update, UpdateKind kind)
    {
        var member = update.ChatMember ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(member.From), member.Chat);
    }

    private static UpdateResolution ResolveMyChatMember(Update update, UpdateKind kind)
    {
        var member = update.MyChatMember ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(member.From), member.Chat);
    }

    private static UpdateResolution ResolveChatJoinRequest(Update update, UpdateKind kind)
    {
        var request = update.ChatJoinRequest ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(request.From), request.Chat);
    }

    private static UpdateResolution ResolveBusinessConnection(Update update, UpdateKind kind)
    {
        var connection = update.BusinessConnection ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(connection.User), null);
    }

    private static UpdateResolution ResolveDeletedBusinessMessages(Update update, UpdateKind kind)
    {
        var deleted = update.DeletedBusinessMessages ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(null, deleted.Chat);
    }

    private static UpdateResolution ResolveMessageReaction(Update update, UpdateKind kind)
    {
        var reaction = update.MessageReaction ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(
            ResolveExclusiveActor(reaction.User, reaction.ActorChat, update, kind),
            reaction.Chat);
    }

    private static UpdateResolution ResolveMessageReactionCount(Update update, UpdateKind kind)
    {
        var counts = update.MessageReactionCount ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(null, counts.Chat);
    }

    private static UpdateResolution ResolveChatBoost(Update update, UpdateKind kind)
    {
        var boosted = update.ChatBoost ?? throw CreateMissingPayloadException(update, kind);
        var actor = ResolveOptionalUserActor(ResolveBoostUser(boosted.Boost.Source));

        return new UpdateResolution(actor, boosted.Chat);
    }

    private static UpdateResolution ResolveRemovedChatBoost(Update update, UpdateKind kind)
    {
        var removed = update.RemovedChatBoost ?? throw CreateMissingPayloadException(update, kind);
        var actor = ResolveOptionalUserActor(ResolveBoostUser(removed.Source));

        return new UpdateResolution(actor, removed.Chat);
    }

    private static UpdateResolution ResolvePurchasedPaidMedia(Update update, UpdateKind kind)
    {
        var purchased = update.PurchasedPaidMedia ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(purchased.From), null);
    }

    private static UpdateResolution ResolveManagedBot(Update update, UpdateKind kind)
    {
        var managed = update.ManagedBot ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(managed.User), null);
    }

    private static UpdateResolution ResolveSubscription(Update update, UpdateKind kind)
    {
        var subscription = update.Subscription ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(subscription.User), null);
    }

    private static UpdateResolution ResolveStoppedMessageGeneration(Update update, UpdateKind kind)
    {
        var stopped = update.StoppedMessageGeneration ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(null, stopped.Chat);
    }

    private static UpdateResolution ResolveWidgetQuery(Update update, UpdateKind kind)
    {
        var query = update.WidgetQuery ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(query.From), query.Chat);
    }

    private static UpdateResolution ResolveSharedWidgetQuery(Update update, UpdateKind kind)
    {
        var query = update.SharedWidgetQuery ?? throw CreateMissingPayloadException(update, kind);

        return new UpdateResolution(CreateUserActor(query.From), null);
    }

    private static Actor ResolveMessageActor(Message message)
    {
        if (message.GuestBotCallerUser is { } guestUser)
        {
            return CreateUserActor(guestUser);
        }

        if (message.GuestBotCallerChat is { } guestChat)
        {
            return CreateChatActor(guestChat);
        }

        if (message.SenderChat is { } senderChat)
        {
            return CreateChatActor(senderChat);
        }

        return CreateUserActor(message.From);
    }

    /// <summary>
    /// Resolves the actor of an update whose payload declares the actor as a complementary pair: the Bot API sets the
    /// user when the actor is not anonymous and the chat when it is, so exactly one of them must be present.
    /// </summary>
    private static Actor ResolveExclusiveActor(User? user, Chat? chat, Update update, UpdateKind kind)
    {
        return (user, chat) switch
        {
            (not null, null) => CreateUserActor(user),
            (null, not null) => CreateChatActor(chat),
            _ => throw CreateActorContractException(update, kind)
        };
    }

    private static User? ResolveBoostUser(ChatBoostSource source)
    {
        return source switch
        {
            ChatBoostSourcePremium premium => premium.User,
            ChatBoostSourceGiftCode giftCode => giftCode.User,
            ChatBoostSourceGiveaway giveaway => giveaway.User,
            _ => null
        };
    }

    /// <summary>
    /// Resolves a user actor when the payload carries one. A missing user is legitimate only where the Bot API
    /// documents it as optional, such as an anonymous giveaway boost.
    /// </summary>
    private static UserActor? ResolveOptionalUserActor(User? user)
    {
        return user is null ? null : CreateUserActor(user);
    }

    private static UserActor CreateUserActor(User? user)
    {
        if (user is null)
        {
            throw new MalformedUpdateException("The update carries no user actor.");
        }

        if (user.Id <= 0)
        {
            throw new MalformedUpdateException(
                string.Create(CultureInfo.InvariantCulture, $"The update carries invalid user id {user.Id}."));
        }

        return new UserActor(new UserId(user.Id), user);
    }

    private static ChatActor CreateChatActor(Chat? chat)
    {
        if (chat is null)
        {
            throw new MalformedUpdateException("The update carries no chat actor.");
        }

        return chat.Id == 0
            ? throw new MalformedUpdateException("The update carries a chat with id 0.")
            : new ChatActor(new ChatId(chat.Id), chat);
    }

    private static MalformedUpdateException CreateActorContractException(Update update, UpdateKind kind)
    {
        return new MalformedUpdateException(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Update {update.Id} declares '{kind}' but does not carry exactly one actor."));
    }

    private static MalformedUpdateException CreateMissingPayloadException(Update update, UpdateKind kind)
    {
        return new MalformedUpdateException(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Update {update.Id} declares '{kind}' but carries no matching payload."));
    }

    internal readonly record struct UpdateResolution(Actor? Actor, Chat? Chat);
}
