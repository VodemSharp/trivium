using System.Diagnostics.CodeAnalysis;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using Trivium.Routing.Attributes;
using Trivium.Sample.Checkout.Enums;
using Trivium.Sample.Checkout.Persistence.Models;
using Trivium.Sample.Checkout.Persistence.Repositories;
using Trivium.Sample.Checkout.Services;
using Trivium.Sample.Checkout.ValueObjects;
using Trivium.Sample.Checkout.Widgets;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Sample.Checkout.Controllers;

[BotController]
internal sealed partial class PassController(
    PassTierRepository tierRepository,
    ConversationStateRepository stateRepository,
    TimeProvider timeProvider,
    MessageCleanupService messageCleanupService,
    ILogger<PassController> logger)
{
    [MessageCommand("/start")]
    [CommandDescription("Start a Trivium Pass order.")]
    public async Task StartAsync(TriviumContext ctx, Message message, CancellationToken ct)
    {
        var tiers = await tierRepository.ListAsync(ct);
        var keyboardRows = tiers
            .Select(tier => new[]
            {
                InlineKeyboardButton.WithCallbackData(
                    $"{tier.Name} · {tier.PriceText}",
                    $"pass:item:{tier.Id}")
            })
            .ToList();

        var keyboard = new InlineKeyboardMarkup(keyboardRows);

        await using var photoStream = EmbeddedPhoto.Welcome.Open();
        var photoInput = InputFile.FromStream(photoStream, EmbeddedPhoto.Welcome.FileName);

        await ctx.BotClient.SendPhoto(
            message.Chat.Id,
            photoInput,
            caption: "<b>Trivium Pass</b>\nDay, week and month passes.",
            parseMode: ParseMode.Html,
            replyMarkup: keyboard,
            cancellationToken: ct);
    }

    [CallbackQuery("pass:item:{item}")]
    public async Task ChoosePassAsync(TriviumContext ctx, CallbackQuery query, CancellationToken ct)
    {
        if (query.Message is not { } message
            || !ctx.Parameters.TryGet("item", out var itemId))
        {
            await ctx.AnswerCallbackAsync("This pass is no longer available.", ct);
            return;
        }

        var selectedTier = await tierRepository.FindAsync(itemId, ct);

        if (selectedTier is not { } tier)
        {
            await ctx.AnswerCallbackAsync("This pass is no longer available.", ct);
            return;
        }

        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var orderPayload = new PassOrder(
            stateRepository.AllocateNumber(),
            new ChatId(message.Chat.Id),
            tier.Id,
            tier.Name,
            tier.PriceInStars,
            PassOrderStatus.ChoosingStartDate);

        var chatData = PassStartDateWidget.SerializeState(
            min: PassStartDate.GetToday(timeProvider),
            max: PassStartDate.GetLastSelectable(timeProvider),
            selected: null,
            confirmed: false,
            revision: 0);

        var widgetMessage = await ctx.BotClient.SendWidget(
            message.Chat.Id,
            html: PassStartDateWidget.Render(),
            chatData: chatData,
            caption: $"{tier.Name} selected.\nWhen should the pass start?",
            width: 288,
            allowQueries: true,
            cancellationToken: ct);

        var orderWithWidgetPayload = orderPayload with
        {
            WidgetMessageId = widgetMessage.Id
        };

        await stateRepository.UpsertAsync(stateKey, orderWithWidgetPayload, ct);
        await messageCleanupService.DeleteSupersededAsync(ctx, new ChatId(message.Chat.Id), message.Id, ct);

        await ctx.AnswerCallbackAsync($"{tier.Name} selected.", ct);
    }

    [WidgetQuery("date:select:{date}")]
    public async Task SelectStartDateAsync(TriviumContext ctx, WidgetQuery query, CancellationToken ct)
    {
        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var conversationState = await stateRepository.FindAsync(stateKey, ct);

        if (!TryGetWidgetOrder(
                query,
                stateKey,
                conversationState,
                out var widgetOrder,
                out var error))
        {
            await ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError(error), ct);
            return;
        }

        var dateText = ctx.Parameters.TryGet("date", out var capturedDate) ? capturedDate : string.Empty;
        var orderPayload = widgetOrder.OrderPayload;
        var dateParsed = PassStartDate.TryParse(dateText, out var selectedDate);
        var isAvailable = dateParsed
            && selectedDate.IsSelectable(timeProvider)
            && orderPayload is { StartDateConfirmed: false, Status: PassOrderStatus.ChoosingStartDate };

        if (!isAvailable)
        {
            await ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError("That start date is not available."), ct);
            return;
        }

        var selectedOrderPayload = orderPayload with
        {
            StartDate = selectedDate,
            WidgetRevision = orderPayload.WidgetRevision + 1
        };

        var updatedState = await stateRepository.UpsertAsync(
            widgetOrder.StateKey,
            selectedOrderPayload,
            ct);

        var updatedOrderPayload = updatedState.Payload;
        var chatData = PassStartDateWidget.SerializeState(
            PassStartDate.GetToday(timeProvider),
            PassStartDate.GetLastSelectable(timeProvider),
            updatedOrderPayload.StartDate,
            confirmed: false,
            updatedOrderPayload.WidgetRevision);

        await ctx.EditWidgetDataAsync(publicData: null, chatData: chatData, ct);
        await ctx.AnswerWidgetAsync(chatData, ct);
    }

    [WidgetQuery("date:confirm")]
    public async Task ConfirmStartDateAsync(TriviumContext ctx, WidgetQuery query, CancellationToken ct)
    {
        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var conversationState = await stateRepository.FindAsync(stateKey, ct);

        if (!TryGetWidgetOrder(
                query,
                stateKey,
                conversationState,
                out var widgetOrder,
                out var error))
        {
            await ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError(error), ct);
            return;
        }

        var orderPayload = widgetOrder.OrderPayload;

        if (orderPayload.StartDateConfirmed || orderPayload.Status != PassOrderStatus.ChoosingStartDate)
        {
            await ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError("Start date is already set."), ct);
            return;
        }

        if (orderPayload.StartDate is not { } startDate || !startDate.IsSelectable(timeProvider))
        {
            await ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError("Choose a start date first."), ct);
            return;
        }

        var confirmedOrderPayload = orderPayload with
        {
            StartDateConfirmed = true,
            Status = PassOrderStatus.InvoiceSent,
            WidgetRevision = orderPayload.WidgetRevision + 1
        };

        var chatData = PassStartDateWidget.SerializeState(
            PassStartDate.GetToday(timeProvider),
            PassStartDate.GetLastSelectable(timeProvider),
            confirmedOrderPayload.StartDate,
            confirmed: true,
            confirmedOrderPayload.WidgetRevision);

        await ctx.EditWidgetDataAsync(publicData: null, chatData: chatData, ct);
        await ctx.AnswerWidgetAsync(chatData, ct);

        var invoiceMessage = await CheckoutController.SendInvoiceAsync(
            ctx,
            confirmedOrderPayload,
            startDate,
            ct);

        var invoicedOrderPayload = confirmedOrderPayload with
        {
            InvoiceMessageId = invoiceMessage.Id
        };

        await stateRepository.UpsertAsync(widgetOrder.StateKey, invoicedOrderPayload, ct);
        await messageCleanupService.DeleteSupersededAsync(
            ctx,
            orderPayload.ChatId,
            orderPayload.WidgetMessageId,
            ct);
    }

    [WidgetQuery("date:sync")]
    public async Task SyncStartDateAsync(TriviumContext ctx, WidgetQuery query, CancellationToken ct)
    {
        var stateKey = ConversationStateKey.CreateFromUpdate(
            ctx.Envelope,
            ConversationStateName.Pass,
            userGlobal: true);

        var conversationState = await stateRepository.FindAsync(stateKey, ct);

        if (!TryGetWidgetOrder(
                query,
                stateKey,
                conversationState,
                out var widgetOrder,
                out var error))
        {
            await ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError(error), ct);
            return;
        }

        var chatData = PassStartDateWidget.SerializeState(
            PassStartDate.GetToday(timeProvider),
            PassStartDate.GetLastSelectable(timeProvider),
            widgetOrder.OrderPayload.StartDate,
            widgetOrder.OrderPayload.StartDateConfirmed,
            widgetOrder.OrderPayload.WidgetRevision);

        await ctx.AnswerWidgetAsync(chatData, ct);
    }

    [WidgetQuery]
    public Task AnswerUnknownWidgetQueryAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogUnknownWidgetQuery(logger);

        return ctx.AnswerWidgetAsync(PassStartDateWidget.SerializeError("Unknown start-date request."), ct);
    }

    [CallbackQuery]
    public Task IgnoreCallbackAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogIgnoredCallback(logger);

        return ctx.AnswerCallbackAsync("This button is no longer active.", ct);
    }

    private static bool TryGetWidgetOrder(
        WidgetQuery query,
        ConversationStateKey stateKey,
        ConversationState<PassOrder>? conversationState,
        [NotNullWhen(true)] out WidgetOrder? widgetOrder,
        [NotNullWhen(false)] out string? error)
    {
        var orderPayload = conversationState?.Payload;

        if (orderPayload is null
            || query.Chat is null
            || query.Chat.Id != orderPayload.ChatId.Value
            || query.MessageId != orderPayload.WidgetMessageId)
        {
            widgetOrder = null;
            error = "This start-date picker has expired.";
            return false;
        }

        if (orderPayload.Status == PassOrderStatus.Paid)
        {
            widgetOrder = null;
            error = "This pass order is already paid.";
            return false;
        }

        widgetOrder = new WidgetOrder(stateKey, orderPayload);
        error = null;
        return true;
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "UnknownWidgetQuery",
        Level = LogLevel.Debug,
        Message = "Ignored an unknown widget query.")]
    private static partial void LogUnknownWidgetQuery(ILogger logger);

    [LoggerMessage(
        EventId = 2,
        EventName = "CallbackIgnored",
        Level = LogLevel.Debug,
        Message = "Ignored a callback query with no active handler.")]
    private static partial void LogIgnoredCallback(ILogger logger);

    private sealed record WidgetOrder(
        ConversationStateKey StateKey,
        PassOrder OrderPayload);
}
