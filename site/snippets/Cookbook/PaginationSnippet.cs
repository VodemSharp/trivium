using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

[BotController]
[Bot("docs-pagination")]
internal static class ItemsController
{
    private const int PageSize = 5;
    private static readonly string[] _items =
    [
        "Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel"
    ];

    [MessageCommand("/items")]
    [CommandDescription("Browse items page by page.")]
    public static Task<Message> StartAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        return ctx.BotClient.SendMessage(
            message.Chat.Id,
            BuildText(1),
            replyMarkup: BuildKeyboard(1),
            cancellationToken: ct);
    }

    [CallbackQuery("page:{number}")]
    public static async Task ShowPageAsync(TriviumContext ctx, CallbackQuery query, CancellationToken ct)
    {
        var found = ctx.Parameters.TryGet("number", out var raw);
        var page = found && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : 1;

        var pageCount = GetPageCount();
        var safePage = Math.Clamp(page, 1, pageCount);
        var toast = $"Page {safePage} of {pageCount}";

        if (query.Message is not { } message)
        {
            await ctx.AnswerCallbackAsync(toast, ct);
            return;
        }

        await ctx.BotClient.EditMessageText(
            message.Chat.Id,
            message.Id,
            BuildText(safePage),
            replyMarkup: BuildKeyboard(safePage),
            cancellationToken: ct);

        await ctx.AnswerCallbackAsync(toast, ct);
    }

    private static int GetPageCount()
    {
        return Math.Max(1, (_items.Length + PageSize - 1) / PageSize);
    }

    private static string BuildText(int page)
    {
        var pageCount = GetPageCount();
        var start = (page - 1) * PageSize;
        var slice = _items.Skip(start).Take(PageSize).ToArray();
        var lines = string.Join("\n", slice.Select(static item => $"- {item}"));

        return $"Page {page} of {pageCount}\n{lines}";
    }

    private static InlineKeyboardMarkup BuildKeyboard(int page)
    {
        var pageCount = GetPageCount();
        var buttons = new List<InlineKeyboardButton>();

        if (page > 1)
        {
            buttons.Add(InlineKeyboardButton.WithCallbackData("Previous", $"page:{page - 1}"));
        }

        if (page < pageCount)
        {
            buttons.Add(InlineKeyboardButton.WithCallbackData("Next", $"page:{page + 1}"));
        }

        return new InlineKeyboardMarkup([buttons]);
    }
}
