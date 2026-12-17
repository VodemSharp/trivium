using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Extensions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.InlineQueryResults;
using Telegram.Bot.Types.Payments;
using Trivium.Bots;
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
    /// <param name="bot">The client of the bot that received the update.</param>
    /// <param name="services">The service scope the update runs in.</param>
    /// <param name="ct">The update's cancellation token.</param>
    /// <param name="match">The matched route, or <see langword="null"/> when nothing matched.</param>
    /// <param name="botInfo">The identity of the bot handling the update, or <see langword="null"/> when it is unknown.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="envelope"/>, <paramref name="bot"/> or <paramref name="services"/> is
    /// <see langword="null"/>.
    /// </exception>
    public TriviumContext(
        UpdateEnvelope envelope,
        ITelegramBotClient bot,
        IServiceProvider services,
        CancellationToken ct,
        RouteMatch? match = null,
        BotInfo? botInfo = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(bot);
        ArgumentNullException.ThrowIfNull(services);

        Envelope = envelope;
        Bot = bot;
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

        return Bot.SendMessage(chat.Id, text, cancellationToken: ct);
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

        return Bot.SendHtml(chat.Id, html);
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

        if (UpdateResolver.TryFindMessage(Envelope.Update, Envelope.Kind, out var target))
        {
            var edited = await Bot.EditMessageText(target.Chat.Id, target.Id, text, cancellationToken: ct);

            return edited;
        }

        if (GetInlineMessageId() is not { } inlineMessageId)
        {
            throw new InvalidOperationException("This update carries no message to edit.");
        }

        await Bot.EditMessageText(inlineMessageId, text, cancellationToken: ct);

        return null;
    }

    /// <summary>
    /// Edits the message the update carries, or the inline message a callback query is attached to, using
    /// Telegram.Bot's HTML helper. Advanced options stay on <see cref="Bot"/>.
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
            var edited = await Bot.EditHtml(target.Chat.Id, target.Id, html);

            return edited;
        }

        if (GetInlineMessageId() is not { } inlineMessageId)
        {
            throw new InvalidOperationException("This update carries no message to edit.");
        }

        await Bot.EditHtmlInline(inlineMessageId, html);

        return null;
    }

    /// <summary>Deletes the message the update carries.</summary>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when Telegram accepts the deletion.</returns>
    /// <exception cref="InvalidOperationException">The update carries no message to delete.</exception>
    public Task DeleteAsync(CancellationToken ct)
    {
        var target = ResolveMessage("This update carries no message to delete.");

        return Bot.DeleteMessage(target.Chat.Id, target.Id, cancellationToken: ct);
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

        return Bot.AnswerCallbackQuery(callback.Id, text, showAlert: showAlert, cancellationToken: ct);
    }

    /// <summary>Answers the inline query the update carries. Pagination and cache options stay on <see cref="Bot"/>.</summary>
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

        return Bot.AnswerInlineQuery(inline.Id, results, cancellationToken: ct);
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

        return Bot.AnswerShippingQuery(shipping.Id, shippingOptions, cancellationToken: ct);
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

        return Bot.AnswerShippingQuery(shipping.Id, errorMessage: errorMessage, cancellationToken: ct);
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

        return Bot.AnswerPreCheckoutQuery(checkout.Id, cancellationToken: ct);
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

        return Bot.AnswerPreCheckoutQuery(checkout.Id, errorMessage, cancellationToken: ct);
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

        return Bot.AnswerGuestQuery(guestQueryId, result, cancellationToken: ct);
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

        var file = await Bot.GetFile(fileId, ct);

        if (file.FileSize is { } sizeBytes && sizeBytes > maxBytes)
        {
            throw CreateFileTooLargeException(fileId, maxBytes);
        }

        await using var limitedDestination = new LimitedWriteStream(destination, fileId, maxBytes, leaveOpen: true);
        await Bot.DownloadFile(file, limitedDestination, ct);

        return file;
    }

    private static InvalidOperationException CreateFileTooLargeException(string fileId, long maxBytes)
    {
        return new InvalidOperationException(
            string.Create(
                CultureInfo.InvariantCulture,
                $"The file '{fileId}' exceeds the {maxBytes}-byte download limit."));
    }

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
