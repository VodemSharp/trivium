using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Extensions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.InlineQueryResults;
using Telegram.Bot.Types.Payments;
using Trivium.Bots;
using Trivium.Routing;
using Trivium.Updates;
using ChatId = Trivium.Identifiers.ChatId;
using UserId = Trivium.Identifiers.UserId;

namespace Trivium;

/// <summary>
/// The handler-facing view of one update: the resolved envelope, the bot client, the update scope and the matched route.
/// Handlers receive one instance per update, take the typed payload as a method parameter, and pass data between
/// middleware stages through <see cref="Items"/>.
/// </summary>
public sealed class TriviumContext
{
    /// <summary>Gets the resolved update.</summary>
    public UpdateEnvelope Envelope { get; }

    /// <summary>Gets the client of the bot that received the update.</summary>
    public ITelegramBotClient BotClient { get; }

    /// <summary>Gets the service scope the update runs in.</summary>
    public IServiceProvider Services { get; }

    /// <summary>Gets the update's cancellation token.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Gets the matched route, or <see langword="null"/> when no route or fallback matched.</summary>
    public RouteMatch? Match { get; }

    /// <summary>
    /// Gets the identity of the bot handling the update, or <see langword="null"/> when the context was created without
    /// one.
    /// </summary>
    public BotInfo? BotInfo { get; }

    /// <summary>Gets the values the matched template captured; empty when nothing matched or nothing was captured.</summary>
    public RouteParameters Parameters => Match?.Parameters ?? RouteParameters.Empty;

    /// <summary>Gets the text left after the matched template; empty when nothing matched.</summary>
    public CommandArguments Arguments => Match?.Arguments ?? CommandArguments.Empty;

    /// <summary>Gets the per-update bag middleware uses to pass data to later stages.</summary>
    public IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();

    /// <summary>Initializes the context for one update.</summary>
    /// <param name="envelope">The resolved update.</param>
    /// <param name="botClient">The client of the bot that received the update.</param>
    /// <param name="services">The service scope the update runs in.</param>
    /// <param name="ct">The update's cancellation token.</param>
    /// <param name="match">The matched route, or <see langword="null"/> when nothing matched.</param>
    /// <param name="botInfo">The identity of the bot handling the update, or <see langword="null"/> when it is unknown.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="envelope"/>, <paramref name="botClient"/> or <paramref name="services"/> is
    /// <see langword="null"/>.
    /// </exception>
    public TriviumContext(
        UpdateEnvelope envelope,
        ITelegramBotClient botClient,
        IServiceProvider services,
        CancellationToken ct,
        RouteMatch? match = null,
        BotInfo? botInfo = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(botClient);
        ArgumentNullException.ThrowIfNull(services);

        Envelope = envelope;
        BotClient = botClient;
        Services = services;
        CancellationToken = ct;
        Match = match;
        BotInfo = botInfo;
    }

    /// <summary>Sends a text message to the update's chat.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="InvalidOperationException">The update carries no chat.</exception>
    public Task<Message> SendAsync(string text, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);

        var chat = ResolveChat();

        return BotClient.SendMessage(chat.Id, text, cancellationToken: ct);
    }

    /// <summary>
    /// Sends an HTML message to the update's chat using Telegram.Bot's HTML helper. The helper parses Telegram HTML,
    /// including its media and keyboard tags; Trivium adds no parser of its own.
    /// </summary>
    /// <param name="html">The message in Telegram HTML.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The messages Telegram sent.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="html"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The update carries no chat.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="ct"/> is already cancelled. Telegram.Bot's HTML helper does not accept a
    /// cancellation token, so cancellation is checked before the request starts.
    /// </exception>
    public Task<Message[]> SendHtmlAsync(string html, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(html);

        ct.ThrowIfCancellationRequested();

        var chat = ResolveChat();

        return BotClient.SendHtml(chat.Id, html);
    }

    /// <summary>Replies to the message the update carries, in the chat it belongs to.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to reply to.</exception>
    public Task<Message> ReplyAsync(string text, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);

        var target = ResolveMessage("This update carries no message to reply to.");

        var replyParameters = new ReplyParameters
        {
            MessageId = target.Id
        };

        return BotClient.SendMessage(target.Chat.Id, text, replyParameters: replyParameters, cancellationToken: ct);
    }

    /// <summary>
    /// Replies to the message the update carries with an ephemeral message. Advanced options stay on
    /// <see cref="BotClient"/>.
    /// </summary>
    /// <param name="text">The message text.</param>
    /// <param name="ephemeral">The ephemeral delivery parameters, including the receiver and callback replacement.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="text"/> or <paramref name="ephemeral"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update carries no message to reply to.</exception>
    public Task<Message> ReplyAsync(string text, EphemeralMessageParameters ephemeral, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(ephemeral);

        var target = ResolveMessage("This update carries no message to reply to.");

        var replyParameters = new ReplyParameters
        {
            MessageId = target.Id
        };

        return BotClient.SendMessage(
            target.Chat.Id,
            text,
            replyParameters: replyParameters,
            ephemeralMessageParameters: ephemeral,
            cancellationToken: ct);
    }

    /// <summary>
    /// Edits the message the update carries, or the inline message a callback query is attached to. Advanced options
    /// stay on <see cref="BotClient"/>.
    /// </summary>
    /// <param name="text">The new message text.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The edited message, or <see langword="null"/> when an inline message was edited because the Bot API does not
    /// return it.
    /// </returns>
    /// <exception cref="InvalidOperationException">The update carries no message to edit.</exception>
    public async Task<Message?> EditAsync(string text, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (UpdateResolver.TryFindMessage(Envelope.Update, Envelope.Kind, out var target))
        {
            var edited = await BotClient.EditMessageText(target.Chat.Id, target.Id, text, cancellationToken: ct);

            return edited;
        }

        if (GetInlineMessageId() is not { } inlineMessageId)
        {
            throw new InvalidOperationException("This update carries no message to edit.");
        }

        await BotClient.EditMessageText(inlineMessageId, text, cancellationToken: ct);

        return null;
    }

    /// <summary>
    /// Edits the message the update carries, or the inline message a callback query is attached to, using
    /// Telegram.Bot's HTML helper. Advanced options stay on <see cref="BotClient"/>.
    /// </summary>
    /// <param name="html">The new message in Telegram HTML.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The edited message, or <see langword="null"/> when an inline message was edited because the Bot API does not
    /// return it.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="html"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The update carries no message to edit.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="ct"/> is already cancelled. Telegram.Bot's HTML helper does not accept a
    /// cancellation token, so cancellation is checked before the request starts.
    /// </exception>
    public async Task<Message?> EditHtmlAsync(string html, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(html);

        ct.ThrowIfCancellationRequested();

        if (UpdateResolver.TryFindMessage(Envelope.Update, Envelope.Kind, out var target))
        {
            var edited = await BotClient.EditHtml(target.Chat.Id, target.Id, html);

            return edited;
        }

        if (GetInlineMessageId() is not { } inlineMessageId)
        {
            throw new InvalidOperationException("This update carries no message to edit.");
        }

        await BotClient.EditHtmlInline(inlineMessageId, html);

        return null;
    }

    /// <summary>Deletes the message the update carries.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the deletion.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to delete.</exception>
    public Task DeleteAsync(CancellationToken ct)
    {
        var target = ResolveMessage("This update carries no message to delete.");

        return BotClient.DeleteMessage(target.Chat.Id, target.Id, cancellationToken: ct);
    }

    /// <summary>Answers the callback query the update carries without showing an alert.</summary>
    /// <param name="text">The text shown to the user, or <see langword="null"/> to answer without a notification.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="InvalidOperationException">The update is not a callback query.</exception>
    public Task AnswerCallbackAsync(string? text, CancellationToken ct)
    {
        return AnswerCallbackAsync(text, false, ct);
    }

    /// <summary>Answers the callback query the update carries.</summary>
    /// <param name="text">The text shown to the user, or <see langword="null"/> to answer without a notification.</param>
    /// <param name="showAlert">Whether to show the text as an alert instead of a top-of-chat notification.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="InvalidOperationException">The update is not a callback query.</exception>
    public Task AnswerCallbackAsync(string? text, bool showAlert, CancellationToken ct)
    {
        var callback = Envelope.Update.CallbackQuery
            ?? throw new InvalidOperationException(
                "This update is not a callback query, so there is no callback to answer.");

        return BotClient.AnswerCallbackQuery(callback.Id, text, showAlert: showAlert, cancellationToken: ct);
    }

    /// <summary>Answers the widget query the update carries.</summary>
    /// <param name="data">Data returned to the widget, 0-1024 bytes, or <see langword="null"/> for none.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="InvalidOperationException">The update is not a widget query.</exception>
    public Task AnswerWidgetAsync(string? data, CancellationToken ct)
    {
        var queryId = ResolveWidgetQueryId();

        return BotClient.AnswerWidgetQuery(queryId, data, cancellationToken: ct);
    }

    /// <summary>
    /// Edits the chat state, and optionally the public state, of the widget in the message the update carries.
    /// Shared-widget public data stays on <see cref="BotClient"/>.
    /// </summary>
    /// <param name="publicData">The new public data, or <see langword="null"/> to leave it unchanged.</param>
    /// <param name="chatData">The new chat data, or <see langword="null"/> to leave it unchanged.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the edit.</returns>
    /// <exception cref="InvalidOperationException">
    /// The update is not a widget query from a message or inline message that can be edited.
    /// </exception>
    public Task EditWidgetDataAsync(string? publicData, string? chatData, CancellationToken ct)
    {
        var query = Envelope.Update.WidgetQuery
            ?? throw new InvalidOperationException(
                "This update is not a widget query from a message, so there is no widget message to edit.");

        if (query.Chat is not null && query.MessageId is { } messageId)
        {
            return BotClient.EditMessageWidgetData(
                query.Chat.Id,
                messageId,
                publicData,
                chatData,
                cancellationToken: ct);
        }

        if (!string.IsNullOrEmpty(query.InlineMessageId))
        {
            return BotClient.EditMessageWidgetData(
                query.InlineMessageId,
                publicData,
                chatData,
                cancellationToken: ct);
        }

        throw new InvalidOperationException("This widget query carries no widget message to edit.");
    }

    /// <summary>Answers the inline query the update carries. Pagination and cache options stay on <see cref="BotClient"/>.</summary>
    /// <param name="results">The results shown to the user.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="results"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The update is not an inline query.</exception>
    public Task AnswerInlineAsync(IEnumerable<InlineQueryResult> results, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(results);

        var inline = Envelope.Update.InlineQuery
            ?? throw new InvalidOperationException(
                "This update is not an inline query, so there is no inline query to answer.");

        return BotClient.AnswerInlineQuery(inline.Id, results, cancellationToken: ct);
    }

    /// <summary>Answers the shipping query the update carries with the available shipping options.</summary>
    /// <param name="shippingOptions">The available shipping options.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="shippingOptions"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update is not a shipping query.</exception>
    public Task AnswerShippingAsync(IEnumerable<ShippingOption> shippingOptions, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(shippingOptions);

        var shipping = Envelope.Update.ShippingQuery
            ?? throw new InvalidOperationException(
                "This update is not a shipping query, so there is no shipping query to answer.");

        return BotClient.AnswerShippingQuery(shipping.Id, shippingOptions, cancellationToken: ct);
    }

    /// <summary>Answers the shipping query the update carries with an error.</summary>
    /// <param name="errorMessage">The message shown to the user explaining why delivery is unavailable.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="errorMessage"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update is not a shipping query.</exception>
    public Task AnswerShippingAsync(string errorMessage, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);

        var shipping = Envelope.Update.ShippingQuery
            ?? throw new InvalidOperationException(
                "This update is not a shipping query, so there is no shipping query to answer.");

        return BotClient.AnswerShippingQuery(shipping.Id, errorMessage: errorMessage, cancellationToken: ct);
    }

    /// <summary>Answers the pre-checkout query the update carries successfully.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="InvalidOperationException">The update is not a pre-checkout query.</exception>
    public Task AnswerPreCheckoutAsync(CancellationToken ct)
    {
        var checkout = Envelope.Update.PreCheckoutQuery
            ?? throw new InvalidOperationException(
                "This update is not a pre-checkout query, so there is no pre-checkout query to answer.");

        return BotClient.AnswerPreCheckoutQuery(checkout.Id, cancellationToken: ct);
    }

    /// <summary>Answers the pre-checkout query the update carries with an error.</summary>
    /// <param name="errorMessage">The message shown to the user explaining why checkout cannot proceed.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="errorMessage"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update is not a pre-checkout query.</exception>
    public Task AnswerPreCheckoutAsync(string errorMessage, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(errorMessage);

        var checkout = Envelope.Update.PreCheckoutQuery
            ?? throw new InvalidOperationException(
                "This update is not a pre-checkout query, so there is no pre-checkout query to answer.");

        return BotClient.AnswerPreCheckoutQuery(checkout.Id, errorMessage, cancellationToken: ct);
    }

    /// <summary>Answers the guest message query the update carries.</summary>
    /// <param name="result">The result sent in response to the guest query.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent guest message.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The update carries no guest query to answer.</exception>
    public Task<SentGuestMessage> AnswerGuestAsync(InlineQueryResult result, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (Envelope.Kind != UpdateKind.GuestMessage
            || !UpdateResolver.TryFindMessage(Envelope.Update, Envelope.Kind, out var message)
            || message.GuestQueryId is not { Length: > 0 } guestQueryId)
        {
            throw new InvalidOperationException("This update carries no guest query to answer.");
        }

        return BotClient.AnswerGuestQuery(guestQueryId, result, cancellationToken: ct);
    }

    /// <summary>Sets a reaction on the message the update carries or reacted to.</summary>
    /// <param name="reactions">The reaction types to set.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the reaction change.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="reactions"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The update carries no message to react to.</exception>
    public Task SetReactionAsync(IEnumerable<ReactionType> reactions, CancellationToken ct)
    {
        return SetReactionAsync(reactions, false, ct);
    }

    /// <summary>Sets a reaction on the message the update carries or reacted to.</summary>
    /// <param name="reactions">The reaction types to set.</param>
    /// <param name="isBig">Whether to animate the reaction.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the reaction change.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="reactions"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The update carries no message to react to.</exception>
    public Task SetReactionAsync(IEnumerable<ReactionType> reactions, bool isBig, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(reactions);

        var target = ResolveReactionTarget();

        return BotClient.SetMessageReaction(target.Chat.Id, target.MessageId, reactions, isBig, ct);
    }

    /// <summary>Removes a reaction from the message the update carries or reacted to.</summary>
    /// <param name="userId">The user whose reaction is removed, if the reaction was added by a user.</param>
    /// <param name="actorChatId">The chat whose reaction is removed, if the reaction was added by a chat.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the reaction removal.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to react to.</exception>
    public Task DeleteReactionAsync(UserId? userId, ChatId? actorChatId, CancellationToken ct)
    {
        var target = ResolveReactionTarget();

        return BotClient.DeleteMessageReaction(
            target.Chat.Id,
            target.MessageId,
            userId?.Value,
            actorChatId?.Value,
            ct);
    }

    /// <summary>Removes recent reactions added by a user or chat in the update's chat.</summary>
    /// <param name="userId">The user whose reactions are removed, if the reactions were added by a user.</param>
    /// <param name="actorChatId">The chat whose reactions are removed, if the reactions were added by a chat.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the reaction removal.</returns>
    /// <exception cref="InvalidOperationException">The update carries no chat.</exception>
    public Task DeleteAllReactionsAsync(UserId? userId, ChatId? actorChatId, CancellationToken ct)
    {
        var chat = ResolveChat();

        return BotClient.DeleteAllMessageReactions(chat.Id, userId?.Value, actorChatId?.Value, ct);
    }

    /// <summary>Refunds a successful Telegram Stars payment made by the update's user actor.</summary>
    /// <param name="telegramPaymentChargeId">The Telegram payment identifier from the successful payment.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the refund.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="telegramPaymentChargeId"/> is empty or whitespace.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update carries no user actor.</exception>
    public Task RefundStarPaymentAsync(string telegramPaymentChargeId, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(telegramPaymentChargeId);

        return Envelope.Actor is UserActor user
            ? BotClient.RefundStarPayment(user.UserId.Value, telegramPaymentChargeId, ct)
            : throw new InvalidOperationException("This update carries no user actor whose payment can be refunded.");
    }

    /// <summary>Verifies the update's user or chat actor on behalf of the bot's organization.</summary>
    /// <param name="customDescription">The custom verification description, or <see langword="null"/> for none.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the verification.</returns>
    /// <exception cref="InvalidOperationException">The update carries no user or chat actor to verify.</exception>
    public Task VerifyAsync(string? customDescription, CancellationToken ct)
    {
        return VerifyAsync(customDescription, ParseMode.None, customDescriptionEntities: null, ct);
    }

    /// <summary>
    /// Verifies the update's user or chat actor on behalf of the bot's organization, with formatting options for the
    /// custom description.
    /// </summary>
    /// <param name="customDescription">The custom verification description, or <see langword="null"/> for none.</param>
    /// <param name="customDescriptionParseMode">The formatting mode for <paramref name="customDescription"/>.</param>
    /// <param name="customDescriptionEntities">
    /// Text-link entities for the custom description, or <see langword="null"/> for none.
    /// </param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the verification.</returns>
    /// <exception cref="InvalidOperationException">The update carries no user or chat actor to verify.</exception>
    public Task VerifyAsync(
        string? customDescription,
        ParseMode customDescriptionParseMode,
        IEnumerable<MessageEntity>? customDescriptionEntities,
        CancellationToken ct)
    {
        return Envelope.Actor switch
        {
            UserActor user => BotClient.VerifyUser(
                user.UserId.Value,
                customDescription,
                customDescriptionParseMode,
                customDescriptionEntities,
                cancellationToken: ct),
            ChatActor chat => BotClient.VerifyChat(
                chat.ChatId.Value,
                customDescription,
                customDescriptionParseMode,
                customDescriptionEntities,
                cancellationToken: ct),
            _ => throw new InvalidOperationException("This update carries no user or chat actor to verify.")
        };
    }

    /// <summary>Removes verification from the update's user or chat actor.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the removal.</returns>
    /// <exception cref="InvalidOperationException">
    /// The update carries no user or chat actor whose verification can be removed.
    /// </exception>
    public Task RemoveVerificationAsync(CancellationToken ct)
    {
        return Envelope.Actor switch
        {
            UserActor user => BotClient.RemoveUserVerification(user.UserId.Value, ct),
            ChatActor chat => BotClient.RemoveChatVerification(chat.ChatId.Value, ct),
            _ => throw new InvalidOperationException(
                "This update carries no user or chat actor whose verification can be removed.")
        };
    }

    /// <summary>Approves the suggested post the update carries.</summary>
    /// <param name="sendDate">When the post should be published, or <see langword="null"/> to keep the suggested date.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the approval.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to approve.</exception>
    public Task ApproveSuggestedPostAsync(DateTimeOffset? sendDate, CancellationToken ct)
    {
        var target = ResolveMessage("This update carries no suggested post to approve.");
        var sendDateValue = sendDate?.UtcDateTime;

        return BotClient.ApproveSuggestedPost(target.Chat.Id, target.Id, sendDateValue, ct);
    }

    /// <summary>Declines the suggested post the update carries.</summary>
    /// <param name="comment">The comment shown to the author, or <see langword="null"/> for none.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the decline.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to decline.</exception>
    public Task DeclineSuggestedPostAsync(string? comment, CancellationToken ct)
    {
        var target = ResolveMessage("This update carries no suggested post to decline.");

        return BotClient.DeclineSuggestedPost(target.Chat.Id, target.Id, comment, ct);
    }

    /// <summary>Sends a live photo to the update's chat.</summary>
    /// <param name="livePhoto">The live photo video.</param>
    /// <param name="photo">The static photo.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="livePhoto"/> or <paramref name="photo"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update carries no chat.</exception>
    public Task<Message> SendLivePhotoAsync(InputFile livePhoto, InputFile photo, CancellationToken ct)
    {
        return SendLivePhotoAsync(livePhoto, photo, caption: null, ct);
    }

    /// <summary>Sends a live photo with a caption to the update's chat.</summary>
    /// <param name="livePhoto">The live photo video.</param>
    /// <param name="photo">The static photo.</param>
    /// <param name="caption">The caption, or <see langword="null"/> for none.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="livePhoto"/> or <paramref name="photo"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">The update carries no chat.</exception>
    public Task<Message> SendLivePhotoAsync(InputFile livePhoto, InputFile photo, string? caption, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(livePhoto);
        ArgumentNullException.ThrowIfNull(photo);

        var chat = ResolveChat();

        return BotClient.SendLivePhoto(chat.Id, livePhoto, photo, caption, cancellationToken: ct);
    }

    /// <summary>Answers the chat join request query the update carries.</summary>
    /// <param name="result">The result of the join request query.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="result"/> is not a defined value.</exception>
    /// <exception cref="InvalidOperationException">The update carries no chat join request query.</exception>
    public Task AnswerChatJoinRequestAsync(ChatJoinRequestQueryResult result, CancellationToken ct)
    {
        var resultValue = result switch
        {
            ChatJoinRequestQueryResult.Approve => "approve",
            ChatJoinRequestQueryResult.Decline => "decline",
            ChatJoinRequestQueryResult.Queue => "queue",
            _ => throw new ArgumentOutOfRangeException(
                nameof(result),
                result,
                "The chat join request query result is not defined.")
        };

        var queryId = ResolveChatJoinRequestQueryId();

        return BotClient.AnswerChatJoinRequestQuery(queryId, resultValue, ct);
    }

    /// <summary>Sends the Mini App URL that answers the chat join request query the update carries.</summary>
    /// <param name="webAppUrl">The HTTPS URL of the Mini App.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the Web App.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="webAppUrl"/> is empty or whitespace.</exception>
    /// <exception cref="InvalidOperationException">The update carries no chat join request query.</exception>
    public Task SendChatJoinRequestWebAppAsync(string webAppUrl, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(webAppUrl);

        var queryId = ResolveChatJoinRequestQueryId();

        return BotClient.SendChatJoinRequestWebApp(queryId, webAppUrl, ct);
    }

    /// <summary>
    /// Downloads a Telegram file into <paramref name="destination"/>, rejecting files larger than
    /// <paramref name="maxBytes"/> before and during the download.
    /// </summary>
    /// <param name="file">The file to download.</param>
    /// <param name="destination">The writable stream that receives the file.</param>
    /// <param name="maxBytes">The largest accepted file size, in bytes.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The file metadata resolved through <c>GetFile</c>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="file"/> or <paramref name="destination"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxBytes"/> is not positive.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the file identifier is empty or <paramref name="destination"/> is not writable.
    /// </exception>
    /// <exception cref="InvalidOperationException">The file exceeds <paramref name="maxBytes"/>.</exception>
    public Task<TGFile> DownloadFileAsync(
        FileBase file,
        Stream destination,
        long maxBytes,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentException.ThrowIfNullOrWhiteSpace(file.FileId);

        return DownloadFileWithLimitAsync(file.FileId, file.FileSize, destination, maxBytes, ct);
    }

    /// <summary>
    /// Downloads a Telegram file into <paramref name="destination"/>, rejecting files larger than
    /// <paramref name="maxBytes"/> before and during the download.
    /// </summary>
    /// <param name="fileId">The Telegram file identifier.</param>
    /// <param name="destination">The writable stream that receives the file.</param>
    /// <param name="maxBytes">The largest accepted file size, in bytes.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The file metadata resolved through <c>GetFile</c>.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="fileId"/> or <paramref name="destination"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="fileId"/> is empty or whitespace or <paramref name="destination"/> is not writable.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maxBytes"/> is not positive.</exception>
    /// <exception cref="InvalidOperationException">The file exceeds <paramref name="maxBytes"/>.</exception>
    public Task<TGFile> DownloadFileAsync(
        string fileId,
        Stream destination,
        long maxBytes,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);
        ArgumentNullException.ThrowIfNull(destination);

        return DownloadFileWithLimitAsync(fileId, declaredSizeBytes: null, destination, maxBytes, ct);
    }

    private Chat ResolveChat()
    {
        if (Envelope.Chat is not { } chat)
        {
            throw new InvalidOperationException(
                "This update carries no chat, so there is nowhere to send a message.");
        }

        return chat;
    }

    private Message ResolveMessage(string exceptionMessage)
    {
        return UpdateResolver.TryFindMessage(Envelope.Update, Envelope.Kind, out var target)
            ? target
            : throw new InvalidOperationException(exceptionMessage);
    }

    private MessageTarget ResolveReactionTarget()
    {
        if (UpdateResolver.TryFindMessage(Envelope.Update, Envelope.Kind, out var message))
        {
            return new MessageTarget(message.Chat, message.Id);
        }

        return Envelope switch
        {
            { Kind: UpdateKind.MessageReaction, Update.MessageReaction: { } reaction } =>
                new MessageTarget(reaction.Chat, reaction.MessageId),
            { Kind: UpdateKind.MessageReactionCount, Update.MessageReactionCount: { } counts } =>
                new MessageTarget(counts.Chat, counts.MessageId),
            _ => throw new InvalidOperationException("This update carries no message to react to.")
        };
    }

    private string ResolveChatJoinRequestQueryId()
    {
        if (Envelope.Kind != UpdateKind.ChatJoinRequest
            || Envelope.Update.ChatJoinRequest is not { } request
            || string.IsNullOrWhiteSpace(request.QueryId))
        {
            throw new InvalidOperationException("This update carries no chat join request query.");
        }

        return request.QueryId;
    }

    private string ResolveWidgetQueryId()
    {
        if (Envelope.Update.WidgetQuery?.Id is { Length: > 0 } widgetQueryId)
        {
            return widgetQueryId;
        }

        if (Envelope.Update.SharedWidgetQuery?.Id is { Length: > 0 } sharedWidgetQueryId)
        {
            return sharedWidgetQueryId;
        }

        throw new InvalidOperationException(
            "This update is not a widget query, so there is no widget query to answer.");
    }

    private string? GetInlineMessageId()
    {
        return Envelope.Update.CallbackQuery?.InlineMessageId;
    }

    private async Task<TGFile> DownloadFileWithLimitAsync(
        string fileId,
        long? declaredSizeBytes,
        Stream destination,
        long maxBytes,
        CancellationToken ct)
    {
        if (maxBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxBytes), maxBytes, "The download limit must be positive.");
        }

        if (!destination.CanWrite)
        {
            throw new ArgumentException("The destination stream must be writable.", nameof(destination));
        }

        if (declaredSizeBytes is { } declaredBytes && declaredBytes > maxBytes)
        {
            throw CreateFileTooLargeException(fileId, maxBytes);
        }

        var file = await BotClient.GetFile(fileId, ct);

        if (file.FileSize is { } sizeBytes && sizeBytes > maxBytes)
        {
            throw CreateFileTooLargeException(fileId, maxBytes);
        }

        await using var limitedDestination = new LimitedWriteStream(destination, fileId, maxBytes, leaveOpen: true);
        await BotClient.DownloadFile(file, limitedDestination, ct);

        return file;
    }

    private static InvalidOperationException CreateFileTooLargeException(string fileId, long maxBytes)
    {
        return new InvalidOperationException(
            string.Create(
                CultureInfo.InvariantCulture,
                $"The file '{fileId}' exceeds the {maxBytes}-byte download limit."));
    }

    private readonly record struct MessageTarget(Chat Chat, int MessageId);

    private sealed class LimitedWriteStream : Stream
    {
        private readonly Stream _destination;
        private readonly string _fileId;
        private readonly bool _leaveOpen;
        private readonly long _maxBytes;

        private long _writtenBytes;

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        internal LimitedWriteStream(Stream destination, string fileId, long maxBytes, bool leaveOpen)
        {
            _destination = destination;
            _fileId = fileId;
            _maxBytes = maxBytes;
            _leaveOpen = leaveOpen;
        }

        public override void Flush()
        {
            _destination.Flush();
        }

        public override Task FlushAsync(CancellationToken ct)
        {
            return _destination.FlushAsync(ct);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            throw new NotSupportedException();
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            EnsureWithinLimit(count);
            _destination.Write(buffer, offset, count);
            _writtenBytes += count;
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            EnsureWithinLimit(buffer.Length);
            _destination.Write(buffer);
            _writtenBytes += buffer.Length;
        }

        public override async Task WriteAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken ct)
        {
            EnsureWithinLimit(count);

            var memory = buffer.AsMemory(offset, count);
            await _destination.WriteAsync(memory, ct);
            _writtenBytes += count;
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        {
            EnsureWithinLimit(buffer.Length);
            await _destination.WriteAsync(buffer, ct);
            _writtenBytes += buffer.Length;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_leaveOpen)
            {
                _destination.Dispose();
            }

            base.Dispose(disposing);
        }

        private void EnsureWithinLimit(int count)
        {
            if (count > _maxBytes - _writtenBytes)
            {
                throw CreateFileTooLargeException(_fileId, _maxBytes);
            }
        }
    }
}
