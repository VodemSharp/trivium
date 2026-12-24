using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Payments;
using Trivium.Routing.Attributes;
using Trivium.Sample.Checkout.Enums;
using Trivium.Sample.Checkout.Persistence.Models;
using Trivium.Sample.Checkout.Persistence.Repositories;
using Trivium.Sample.Checkout.ValueObjects;

namespace Trivium.Sample.Checkout.Controllers;

[BotController]
internal sealed partial class CheckoutController(
    ConversationStateRepository stateRepository,
    TimeProvider timeProvider,
    ILogger<CheckoutController> logger)
{
    private const string Currency = "XTR";

    [MessageCommand("/cancel")]
    [CommandDescription("Cancel the current pass order.")]
    public async Task CancelAsync(TriviumContext ctx, CancellationToken ct)
    {
        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var conversationState = await stateRepository.FindAsync(stateKey, ct);

        if (conversationState is null || conversationState.Payload.Status == PassOrderStatus.Paid)
        {
            await ctx.ReplyAsync("No active pass order to cancel.", ct);
            return;
        }

        await stateRepository.DeleteAsync(stateKey, ct);
        await ctx.ReplyAsync("Pass order cancelled.", ct);
    }

    [MessageCommand("/paysupport")]
    [CommandDescription("Get help with a Stars payment.")]
    public Task PaymentSupportAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogPaymentSupportRequested(logger);

        return ctx.ReplyAsync(
            "For help with a Stars payment, contact the shop owner and include your pass number.",
            ct);
    }

    [MessageCommand]
    public async Task FulfillPassAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        if (message.SuccessfulPayment is not { } payment)
        {
            return;
        }

        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var conversationState = await stateRepository.FindAsync(stateKey, ct);
        var orderPayload = conversationState?.Payload;

        if (!TryValidatePayment(
                logger,
                "successful payment",
                orderPayload,
                payment.InvoicePayload,
                payment.Currency,
                payment.TotalAmount,
                out var validatedOrderPayload))
        {
            await RefundRejectedPaymentAsync(ctx, stateKey, orderPayload, payment, ct);
            return;
        }

        var paidOrderPayload = validatedOrderPayload with
        {
            TelegramChargeId = payment.TelegramPaymentChargeId,
            Status = PassOrderStatus.Paid
        };

        var paidState = await stateRepository.UpsertAsync(stateKey, paidOrderPayload, ct);
        var paidPayload = paidState.Payload;
        var startDate = paidPayload.StartDate ?? PassStartDate.GetToday(timeProvider);
        var startDateText = startDate.Format();
        var heading = string.Create(
            CultureInfo.InvariantCulture,
            $"✅ Trivium Pass #{paidPayload.Number} is ready!\n\n🎫 {paidPayload.TierName} · starts {startDateText}");

        var codeLine = string.Create(CultureInfo.InvariantCulture, $"🔑 Your pass code: TRIVIUM-{paidPayload.Number}");
        var confirmation = string.Concat(heading, "\n", codeLine);
        var passPhoto = EmbeddedPhoto.ResolveForTier(paidPayload.TierId);

        await using var photoStream = passPhoto.Open();
        var photoInput = InputFile.FromStream(photoStream, passPhoto.FileName);

        await ctx.BotClient.SendPhoto(
            message.Chat.Id,
            photoInput,
            caption: confirmation,
            cancellationToken: ct);
    }

    [PreCheckoutQuery]
    public async Task ApprovePreCheckoutAsync(
        TriviumContext ctx,
        PreCheckoutQuery query,
        CancellationToken ct)
    {
        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var conversationState = await stateRepository.FindAsync(stateKey, ct);
        var orderPayload = conversationState?.Payload;

        if (!TryValidatePayment(
                logger,
                "pre-checkout query",
                orderPayload,
                query.InvoicePayload,
                query.Currency,
                query.TotalAmount,
                out _))
        {
            await ctx.AnswerPreCheckoutAsync("This pass is no longer available.", ct);
            return;
        }

        await ctx.AnswerPreCheckoutAsync(ct);
    }

    internal static Task<Message> SendInvoiceAsync(
        TriviumContext ctx,
        PassOrder orderPayload,
        PassStartDate startDate,
        CancellationToken ct)
    {
        var title = string.Create(CultureInfo.InvariantCulture, $"Trivium Pass #{orderPayload.Number}");

        var prices = new[]
        {
            new LabeledPrice(orderPayload.TierName, orderPayload.PriceInStars)
        };

        return ctx.BotClient.SendInvoice(
            orderPayload.ChatId.Value,
            title: title,
            description: $"{orderPayload.TierName} · Starts {startDate.Format()}",
            payload: orderPayload.PaymentPayload,
            providerToken: string.Empty,
            currency: Currency,
            prices: prices,
            cancellationToken: ct);
    }

    private async Task RefundRejectedPaymentAsync(
        TriviumContext ctx,
        ConversationStateKey stateKey,
        PassOrder? orderPayload,
        SuccessfulPayment payment,
        CancellationToken ct)
    {
        if (orderPayload is { Status: PassOrderStatus.Paid or PassOrderStatus.Refunded }
            || !stateRepository.TryClaimRefund(payment.TelegramPaymentChargeId))
        {
            return;
        }

        try
        {
            await ctx.RefundStarPaymentAsync(payment.TelegramPaymentChargeId, ct);
        }
        catch
        {
            stateRepository.ReleaseRefundClaim(payment.TelegramPaymentChargeId);
            throw;
        }

        if (orderPayload is not null
            && string.Equals(payment.InvoicePayload, orderPayload.PaymentPayload, StringComparison.Ordinal))
        {
            var refundedOrderPayload = orderPayload with
            {
                TelegramChargeId = payment.TelegramPaymentChargeId,
                Status = PassOrderStatus.Refunded
            };

            await stateRepository.UpsertAsync(stateKey, refundedOrderPayload, ct);
        }

        LogPaymentRefunded(logger);
    }

    private static bool TryValidatePayment(
        ILogger logger,
        string paymentSource,
        PassOrder? orderPayload,
        string invoicePayload,
        string currency,
        long totalAmount,
        [NotNullWhen(true)] out PassOrder? validatedOrderPayload)
    {
        validatedOrderPayload = null;

        if (orderPayload is null)
        {
            LogOrderMissing(logger, paymentSource);
            return false;
        }

        if (orderPayload.Status != PassOrderStatus.InvoiceSent)
        {
            LogOrderNotInvoiced(logger, paymentSource, orderPayload.Number, orderPayload.Status);
            return false;
        }

        if (!string.Equals(invoicePayload, orderPayload.PaymentPayload, StringComparison.Ordinal))
        {
            LogPayloadMismatch(logger, paymentSource, orderPayload.Number);
            return false;
        }

        if (!string.Equals(currency, Currency, StringComparison.Ordinal))
        {
            LogCurrencyMismatch(logger, paymentSource, orderPayload.Number, currency, Currency);
            return false;
        }

        if (totalAmount != orderPayload.PriceInStars)
        {
            LogAmountMismatch(logger, paymentSource, orderPayload.Number, totalAmount, orderPayload.PriceInStars);
            return false;
        }

        validatedOrderPayload = orderPayload;
        return true;
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "PaymentOrderMissing",
        Level = LogLevel.Warning,
        Message = "Rejected {PaymentSource}: no active pass order exists.")]
    private static partial void LogOrderMissing(ILogger logger, string paymentSource);

    [LoggerMessage(
        EventId = 2,
        EventName = "PaymentOrderNotInvoiced",
        Level = LogLevel.Warning,
        Message = "Rejected {PaymentSource} for pass #{PassNumber}: order status is {OrderStatus}, expected InvoiceSent.")]
    private static partial void LogOrderNotInvoiced(
        ILogger logger,
        string paymentSource,
        int passNumber,
        PassOrderStatus orderStatus);

    [LoggerMessage(
        EventId = 3,
        EventName = "PaymentPayloadMismatch",
        Level = LogLevel.Warning,
        Message = "Rejected {PaymentSource} for pass #{PassNumber}: invoice payload does not match.")]
    private static partial void LogPayloadMismatch(ILogger logger, string paymentSource, int passNumber);

    [LoggerMessage(
        EventId = 4,
        EventName = "PaymentCurrencyMismatch",
        Level = LogLevel.Warning,
        Message = "Rejected {PaymentSource} for pass #{PassNumber}: received currency {ActualCurrency}, expected {ExpectedCurrency}.")]
    private static partial void LogCurrencyMismatch(
        ILogger logger,
        string paymentSource,
        int passNumber,
        string actualCurrency,
        string expectedCurrency);

    [LoggerMessage(
        EventId = 5,
        EventName = "PaymentAmountMismatch",
        Level = LogLevel.Warning,
        Message = "Rejected {PaymentSource} for pass #{PassNumber}: received {ActualAmount}, expected {ExpectedAmount} Stars.")]
    private static partial void LogAmountMismatch(
        ILogger logger,
        string paymentSource,
        int passNumber,
        long actualAmount,
        long expectedAmount);

    [LoggerMessage(
        EventId = 6,
        EventName = "PaymentSupportRequested",
        Level = LogLevel.Information,
        Message = "Payment support requested.")]
    private static partial void LogPaymentSupportRequested(ILogger logger);

    [LoggerMessage(
        EventId = 7,
        EventName = "PaymentRefunded",
        Level = LogLevel.Information,
        Message = "Refunded rejected Stars payment.")]
    private static partial void LogPaymentRefunded(ILogger logger);
}
