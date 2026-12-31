using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Payments;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

[BotController]
[Bot("docs-payments")]
internal static class PaymentController
{
    [MessageCommand("/buy")]
    [CommandDescription("Send a sample Stars invoice.")]
    public static Task BuyAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        var prices = new[]
        {
            new LabeledPrice("Sample item", 100)
        };

        return ctx.BotClient.SendInvoice(
            message.Chat.Id,
            title: "Sample item",
            description: "One sample item",
            payload: "order:42",
            providerToken: "",
            currency: "XTR",
            prices: prices,
            cancellationToken: ct);
    }

    [PreCheckoutQuery]
    public static Task ApprovePreCheckoutAsync(TriviumContext ctx, PreCheckoutQuery query, CancellationToken ct)
    {
        // Replace with a lookup of your order record: verify payload, amount, currency and user.
        var valid = query.InvoicePayload.StartsWith("order:", StringComparison.Ordinal) && query.TotalAmount > 0;

        return valid
            ? ctx.AnswerPreCheckoutAsync(ct)
            : ctx.AnswerPreCheckoutAsync("This order is no longer available.", ct);
    }

    [MessageCommand]
    public static async Task FulfillOrderAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        if (message.SuccessfulPayment is not { } payment)
        {
            return;
        }

        // Persist TelegramPaymentChargeId with a unique constraint before fulfilling, so retries are idempotent.
        var reply = ctx.ReplyAsync(
            $"Received {payment.TotalAmount} {payment.Currency} for {payment.InvoicePayload}.",
            ct);

        await reply;
    }

    [MessageCommand("/refund")]
    [CommandDescription("Refund a Stars payment by charge id.")]
    public static Task RefundAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.RefundStarPaymentAsync("replace-with-telegram-payment-charge-id", ct);
    }
}
