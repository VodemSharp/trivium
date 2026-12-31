using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

[BotController]
[Bot("docs-media")]
internal static class MediaController
{
    private const long MaxDownloadBytes = 5 * 1024 * 1024;

    [MessageCommand("/photo")]
    [CommandDescription("Send a sample photo.")]
    public static Task SendPhotoAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        var photo = InputFile.FromFileId("replace-with-a-telegram-file-id");

        return ctx.BotClient.SendPhoto(
            message.Chat.Id,
            photo,
            caption: "Sent through ITelegramBotClient",
            cancellationToken: ct);
    }

    [MessageCommand("/id")]
    [CommandDescription("Echo file ids from a media message.")]
    public static Task ShowFileIdsAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        var lines = new List<string>();

        if (message.Photo is { Length: > 0 } photos)
        {
            lines.Add($"photo: {photos[^1].FileId}");
        }

        if (message.Document is { } document)
        {
            lines.Add($"document: {document.FileId}");
        }

        if (message.MediaGroupId is { } group)
        {
            lines.Add($"media group: {group}");
        }

        var replyText = lines.Count == 0 ? "Attach a photo or document to /id." : string.Join("\n", lines);

        return ctx.ReplyAsync(replyText, ct);
    }

    [MessageCommand]
    public static async Task HandleDocumentAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        if (message.Document is not { } document)
        {
            return;
        }

        await using var destination = new MemoryStream();

        await ctx.DownloadFileAsync(document, destination, MaxDownloadBytes, ct);
        await ctx.ReplyAsync($"Received {destination.Length} bytes ({document.FileName}).", ct);
    }
}
