using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

[BotController]
[Bot("docs-callbacks")]
internal static class CallbackController
{
    [MessageCommand("/settings")]
    [CommandDescription("Open settings with inline buttons.")]
    public static Task OpenAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        var keyboard = new InlineKeyboardMarkup(
        [
            [InlineKeyboardButton.WithCallbackData("Theme", "v1:menu:theme")],
            [InlineKeyboardButton.WithCallbackData("Alerts", "v1:menu:alerts")]
        ]);

        return ctx.BotClient.SendMessage(
            message.Chat.Id,
            "Choose a setting:",
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    [CallbackQuery("v1:menu:{section}")]
    public static async Task OpenSectionAsync(TriviumContext ctx, CancellationToken ct)
    {
        var found = ctx.Parameters.TryGet("section", out var section);
        var label = found ? section : "unknown";

        await ctx.EditAsync($"Settings section: {label}", ct);
        await ctx.AnswerCallbackAsync($"Opening {label}", ct);
    }

    [CallbackQuery]
    public static Task AnswerStaleAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.AnswerCallbackAsync("This button is no longer active.", ct);
    }
}
