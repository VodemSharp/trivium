using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium;

/// <summary>
/// The handler-facing view of one update: the resolved envelope, the bot client, the update scope and the matched route.
/// Handlers receive one instance per update, take the typed payload as a method parameter, and pass data between
/// middleware stages through <see cref="Items"/>.
/// </summary>
public sealed class TriviumContext
{
    /// <summary>Initializes the context for one update.</summary>
    /// <param name="envelope">The resolved update.</param>
    /// <param name="bot">The client of the bot that received the update.</param>
    /// <param name="services">The service scope the update runs in.</param>
    /// <param name="ct">The update's cancellation token.</param>
    /// <param name="match">The matched route, or <see langword="null"/> when nothing matched.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="envelope"/>, <paramref name="bot"/> or <paramref name="services"/> is
    /// <see langword="null"/>.
    /// </exception>
    public TriviumContext(
        UpdateEnvelope envelope,
        ITelegramBotClient bot,
        IServiceProvider services,
        CancellationToken ct,
        RouteMatch? match = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(bot);
        ArgumentNullException.ThrowIfNull(services);

        Envelope = envelope;
        Bot = bot;
        Services = services;
        CancellationToken = ct;
        Match = match;
    }

    /// <summary>Gets the resolved update.</summary>
    public UpdateEnvelope Envelope { get; }

    /// <summary>Gets the client of the bot that received the update.</summary>
    public ITelegramBotClient Bot { get; }

    /// <summary>Gets the service scope the update runs in.</summary>
    public IServiceProvider Services { get; }

    /// <summary>Gets the update's cancellation token.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Gets the matched route, or <see langword="null"/> when no route or fallback matched.</summary>
    public RouteMatch? Match { get; }

    /// <summary>Gets the values the matched template captured; empty when nothing matched or nothing was captured.</summary>
    public RouteParameters Parameters => Match?.Parameters ?? RouteParameters.Empty;

    /// <summary>Gets the text left after the matched template; empty when nothing matched.</summary>
    public CommandArguments Arguments => Match?.Arguments ?? CommandArguments.Empty;

    /// <summary>Gets the per-update bag middleware uses to pass data to later stages.</summary>
    public IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();

    /// <summary>Sends a text message to the update's chat.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="InvalidOperationException">The update carries no chat.</exception>
    public Task<Message> SendAsync(string text, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (Envelope.Chat is not { } chat)
        {
            throw new InvalidOperationException(
                "This update carries no chat, so there is nowhere to send a message.");
        }

        return Bot.SendMessage(chat.Id, text, cancellationToken: ct);
    }

    /// <summary>Replies to the message the update carries, in the chat it belongs to.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The sent message.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to reply to.</exception>
    public Task<Message> ReplyAsync(string text, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (TargetMessage is not { } target)
        {
            throw new InvalidOperationException("This update carries no message to reply to.");
        }

        var replyParameters = new ReplyParameters
        {
            MessageId = target.Id
        };

        return Bot.SendMessage(target.Chat.Id, text, replyParameters: replyParameters, cancellationToken: ct);
    }

    /// <summary>
    /// Edits the message the update carries, or the inline message a callback query is attached to. Advanced options
    /// stay on <see cref="Bot"/>.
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

        if (TargetMessage is { } target)
        {
            var edited = await Bot.EditMessageText(target.Chat.Id, target.Id, text, cancellationToken: ct);

            return edited;
        }

        if (Envelope.Update.CallbackQuery?.InlineMessageId is not { } inlineMessageId)
        {
            throw new InvalidOperationException("This update carries no message to edit.");
        }

        await Bot.EditMessageText(inlineMessageId, text, cancellationToken: ct);

        return null;
    }

    /// <summary>Answers the callback query the update carries.</summary>
    /// <param name="text">The text shown to the user, or <see langword="null"/> to answer without a notification.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the answer.</returns>
    /// <exception cref="InvalidOperationException">The update is not a callback query.</exception>
    public Task AnswerAsync(string? text, CancellationToken ct)
    {
        if (Envelope.Update.CallbackQuery is not { } callback)
        {
            throw new InvalidOperationException(
                "This update is not a callback query, so there is no callback to answer.");
        }

        return Bot.AnswerCallbackQuery(callback.Id, text, cancellationToken: ct);
    }

    private Message? TargetMessage => Envelope.Kind switch
    {
        UpdateKind.Message => Envelope.Update.Message,
        UpdateKind.EditedMessage => Envelope.Update.EditedMessage,
        UpdateKind.ChannelPost => Envelope.Update.ChannelPost,
        UpdateKind.EditedChannelPost => Envelope.Update.EditedChannelPost,
        UpdateKind.BusinessMessage => Envelope.Update.BusinessMessage,
        UpdateKind.EditedBusinessMessage => Envelope.Update.EditedBusinessMessage,
        UpdateKind.GuestMessage => Envelope.Update.GuestMessage,
        UpdateKind.CallbackQuery => Envelope.Update.CallbackQuery?.Message,
        _ => null
    };
}
