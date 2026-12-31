using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.Payments;
using Telegram.Bot.Types.ReplyMarkups;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Preview;

internal sealed record PreviewOrder(int Number);

[BotController]
[Bot("docs-preview")]
internal static class ProductPreviewController
{
    [CommandDescription("Start a Trivium Pass order.")]
    #region start
    [MessageCommand("/start")]
    public static Task<Message> StartAsync(
        TriviumContext ctx,
        Message message,
        CancellationToken ct)
    {
        return ctx.BotClient.SendPhoto(
            message.Chat.Id,
            InputFile.FromFileId("pass-welcome"),
            caption: "<b>Trivium Pass</b>\n"
                + "Day, week and month passes.",
            parseMode: ParseMode.Html,
            replyMarkup: BuildPassKeyboard(),
            cancellationToken: ct);
    }
    #endregion start

    #region choose
    [CallbackQuery("pass:item:{id}")]
    public static async Task ChoosePassAsync(
        TriviumContext ctx,
        CancellationToken ct)
    {
        var found = ctx.Parameters.TryGet(
            "id", out var id);

        var passId = found ? id : "unknown";

        await SendStartDateWidgetAsync(
            ctx, passId, ct);

        await ctx.DeleteAsync(ct);
        await ctx.AnswerCallbackAsync(
            "Pass selected.", ct);
    }
    #endregion choose

    private static Task<Message> SendStartDateWidgetAsync(
        TriviumContext ctx,
        string passId,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var message = ctx.Envelope.Update.CallbackQuery?.Message
            ?? throw new InvalidOperationException("The preview callback has no message.");

        return SendWidgetAsync(
            ctx,
            message,
            passId,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            ct);
    }

    private static Task<Message> SendWidgetAsync(
        TriviumContext ctx,
        Message message,
        string passId,
        DateTime min,
        DateTime max,
        CancellationToken ct)
    {
        _ = passId;

        #region widget
        // Telegram HTML widget
        var data = PassStartDateWidget.SerializeState(
            min, max, null, false, 0);

        return ctx.BotClient.SendWidget(
            message.Chat.Id,
            html: PassStartDateWidget.Render(),
            caption: "Week Pass selected.\n"
                + "When should the pass start?",
            width: 288,
            chatData: data,
            allowQueries: true,
            cancellationToken: ct);
        #endregion widget
    }

    internal static Task<Message> SendInvoiceAsync(
        TriviumContext ctx,
        ChatId chatId,
        PreviewOrder order,
        CancellationToken ct)
    {
        #region invoice
        // called from ConfirmStartDateAsync
        return ctx.BotClient.SendInvoice(
            chatId,
            title: $"Trivium Pass #{order.Number}",
            description: "Week Pass · Starts 24 Dec",
            payload: $"pass:{order.Number}",
            providerToken: "",
            currency: "XTR",
            prices: [new LabeledPrice("Week Pass", 12)],
            cancellationToken: ct);
        #endregion invoice
    }

    [SuppressMessage(
        "Style",
        "IDE0060:Remove unused parameter",
        Justification = "The preview demonstrates the fixed handler signature.")]
    [SuppressMessage(
        "ReSharper",
        "UnusedParameter.Global",
        Justification = "The preview demonstrates the fixed handler signature.")]
    #region precheckout
    [PreCheckoutQuery]
    public static Task ApprovePreCheckoutAsync(
        TriviumContext ctx,
        PreCheckoutQuery query,
        CancellationToken ct)
        => ctx.AnswerPreCheckoutAsync(ct);
    #endregion precheckout

    private static InlineKeyboardMarkup BuildPassKeyboard()
    {
        return new InlineKeyboardMarkup(
        [
            [InlineKeyboardButton.WithCallbackData("Day Pass · 5 Stars", "pass:item:day")],
            [InlineKeyboardButton.WithCallbackData("Week Pass · 12 Stars", "pass:item:week")],
            [InlineKeyboardButton.WithCallbackData("Month Pass · 25 Stars", "pass:item:month")]
        ]);
    }
}

internal static class PassStartDateWidget
{
    internal static string Render()
    {
        return "<div class=\"trivium-pass-calendar\"></div>";
    }

    internal static string SerializeState(
        DateTime min,
        DateTime max,
        DateTime? selected,
        bool confirmed,
        int revision)
    {
        var selectedText = selected?.ToString("O", CultureInfo.InvariantCulture) ?? "null";

        return string.Create(
            CultureInfo.InvariantCulture,
            $"min={min:O};max={max:O};selected={selectedText};confirmed={confirmed};revision={revision}");
    }
}
