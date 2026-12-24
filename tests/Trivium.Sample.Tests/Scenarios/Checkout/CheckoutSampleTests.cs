extern alias CheckoutSample;
using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.Payments;
using Telegram.Bot.Types.ReplyMarkups;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using ChatId = Trivium.Identifiers.ChatId;
using CheckoutApplication = CheckoutSample::Trivium.Generated.TriviumApplication;
using CheckoutConversationStateKey = CheckoutSample::Trivium.Sample.Checkout.ValueObjects.ConversationStateKey;
using CheckoutConversationStateName = CheckoutSample::Trivium.Sample.Checkout.ValueObjects.ConversationStateName;
using CheckoutEmbeddedPhoto = CheckoutSample::Trivium.Sample.Checkout.ValueObjects.EmbeddedPhoto;
using CheckoutMessageCleanupService = CheckoutSample::Trivium.Sample.Checkout.Services.MessageCleanupService;
using CheckoutOptions = CheckoutSample::Trivium.Sample.Checkout.Options.SampleOptions;
using CheckoutOrder = CheckoutSample::Trivium.Sample.Checkout.Persistence.Models.PassOrder;
using CheckoutOrderStatus = CheckoutSample::Trivium.Sample.Checkout.Enums.PassOrderStatus;
using CheckoutPassStartDate = CheckoutSample::Trivium.Sample.Checkout.ValueObjects.PassStartDate;
using CheckoutPassTierRepository = CheckoutSample::Trivium.Sample.Checkout.Persistence.Repositories.PassTierRepository;
using CheckoutStartDateWidget = CheckoutSample::Trivium.Sample.Checkout.Widgets.PassStartDateWidget;
using CheckoutStateRepository =
    CheckoutSample::Trivium.Sample.Checkout.Persistence.Repositories.ConversationStateRepository;

namespace Trivium.Sample.Tests.Scenarios.Checkout;

public sealed class CheckoutSampleTests
{
    private const long BotId = 100;
    private const long ChatIdValue = 42;
    private const long UserIdValue = 7;
    private const int WidgetMessageId = 55;

    private const string InitialChatData =
        """
        {
          "min": "2026-12-20",
          "max": "2027-02-18",
          "selected": null,
          "confirmed": false,
          "revision": 0
        }
        """;

    private const string SelectedChatData =
        """
        {
          "min": "2026-12-20",
          "max": "2027-02-18",
          "selected": "2026-12-24",
          "confirmed": false,
          "revision": 1
        }
        """;

    private const string ConfirmedChatData =
        """
        {
          "min": "2026-12-20",
          "max": "2027-02-18",
          "selected": "2026-12-24",
          "confirmed": true,
          "revision": 2
        }
        """;

    private const string PaymentPayload = "pass:4821";
    private static readonly DateTimeOffset _fixedNow = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AllowedUpdates_IncludeWidgetQueryAndPayments()
    {
        // Act
        var updates = CheckoutApplication.GetAllowedUpdates("main");

        // Assert
        Assert.Equal(
            [UpdateType.Message, UpdateType.CallbackQuery, UpdateType.PreCheckoutQuery, UpdateType.WidgetQuery],
            updates);
    }

    [Fact]
    public async Task PassTiers_AllHaveEmbeddedPassPhotos()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var repository = new CheckoutPassTierRepository();
        var tiers = await repository.ListAsync(ct);

        // Act / Assert
        foreach (var tier in tiers)
        {
            var photo = CheckoutEmbeddedPhoto.ResolveForTier(tier.Id);

            Assert.Equal($"pass-shop-{tier.Id}.webp", photo.FileName);

            await using var stream = photo.Open();
            Assert.True(stream.Length > 0);
        }
    }

    [Fact]
    public async Task PassStartDateWidget_StaysWithinBotApiSizeLimitsAndUsesTelegramWidget()
    {
        // Arrange
        var html = CheckoutStartDateWidget.Render();
        var bytes = Encoding.UTF8.GetBytes(html);
        var ct = TestContext.Current.CancellationToken;

        // Act
        using var buffer = new MemoryStream();
        await using (var zlib = new ZLibStream(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            await zlib.WriteAsync(bytes, ct);
        }

        // Assert
        Assert.DoesNotContain('\0', html);
        Assert.DoesNotContain("{{", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<svg", html, StringComparison.Ordinal);
        Assert.InRange(bytes.Length, 1, 32 * 1024);
        Assert.InRange(buffer.Length, 1, 4 * 1024);
        Assert.Contains("TelegramWidget", html, StringComparison.Ordinal);
        Assert.Contains("chatDataChanged", html, StringComparison.Ordinal);
        Assert.Contains("date:select:", html, StringComparison.Ordinal);
        Assert.Contains("date:confirm", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Start_SendsWelcomePhotoWithPassChoices()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply());

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(BotId),
            UpdateBuilder.CreateMessage("/start", ChatIdValue, UserIdValue),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendPhotoRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(ChatIdValue, chatId.Identifier);
        Assert.Equal("<b>Trivium Pass</b>\nDay, week and month passes.", request.Caption);
        Assert.Equal(ParseMode.Html, request.ParseMode);
        Assert.IsType<InputFileStream>(request.Photo);

        var keyboard = Assert.IsType<InlineKeyboardMarkup>(request.ReplyMarkup);
        var buttons = keyboard.InlineKeyboard.SelectMany(static row => row).ToArray();

        Assert.Equal(
            ["Day Pass · 5 Stars", "Week Pass · 12 Stars", "Month Pass · 25 Stars"],
            buttons.Select(static button => button.Text));

        Assert.Equal(
            ["pass:item:day", "pass:item:week", "pass:item:month"],
            buttons.Select(static button => button.CallbackData));
    }

    [Fact]
    public async Task FullOrderFlow_UsesWidgetQueriesStarsInvoiceAndPayment()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply(messageId: WidgetMessageId));
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act: /start, Week Pass
        await DispatchAsync(dispatcher, UpdateBuilder.CreateMessage("/start", ChatIdValue, UserIdValue), ct);

        var startRequestsStart = bot.Requests.Count;
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateCallbackQuery("pass:item:week", ChatIdValue, UserIdValue),
            ct);

        // Assert: one widget message is sent, then the welcome photo and keyboard are removed
        var callbackRequests = bot.Requests.Skip(startRequestsStart).ToArray();

        var sendWidget = Assert.IsType<SendWidgetRequest>(callbackRequests[0]);

        Assert.Equal(RenderPassStartDateWidget(), sendWidget.Html);
        Assert.Equal(InitialChatData, sendWidget.ChatData);
        Assert.Equal("Week Pass selected.\nWhen should the pass start?", sendWidget.Caption);
        Assert.Equal(288, sendWidget.Width);
        Assert.Null(sendWidget.Height);
        Assert.True(sendWidget.AllowQueries);

        var deleteWelcome = Assert.IsType<DeleteMessageRequest>(callbackRequests[1]);
        var welcomeChatId = deleteWelcome.ChatId;

        Assert.NotNull(welcomeChatId);
        Assert.Equal(ChatIdValue, welcomeChatId.Identifier);
        Assert.Equal(1, deleteWelcome.MessageId);

        var answer = Assert.IsType<AnswerCallbackQueryRequest>(callbackRequests[2]);
        Assert.Equal("callback", answer.CallbackQueryId);
        Assert.Equal("Week Pass selected.", answer.Text);

        var repository = provider.GetRequiredService<CheckoutStateRepository>();
        var activeState = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(activeState);
        Assert.Equal(1, activeState.Version);
        Assert.Equal(WidgetMessageId, activeState.Payload.WidgetMessageId);
        Assert.Equal(4821, activeState.Payload.Number);
        Assert.Equal(12, activeState.Payload.PriceInStars);
        Assert.Equal(CheckoutOrderStatus.ChoosingStartDate, activeState.Payload.Status);

        // Act: select start date in the widget
        var beforeSelect = bot.Requests.Count;
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:select:2026-12-24",
                ChatIdValue,
                UserIdValue,
                updateId: 4,
                messageId: WidgetMessageId),
            ct);

        // Assert: widget state edit and answer
        var selectRequests = bot.Requests.Skip(beforeSelect).ToArray();
        var selectEdit = Assert.IsType<EditMessageWidgetDataRequest>(selectRequests[0]);
        var chatId = selectEdit.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(ChatIdValue, chatId.Identifier);
        Assert.Equal(WidgetMessageId, selectEdit.MessageId);
        Assert.Equal(SelectedChatData, selectEdit.ChatData);

        var selectAnswer = Assert.IsType<AnswerWidgetQueryRequest>(selectRequests[1]);
        Assert.Equal("widget-query", selectAnswer.WidgetQueryId);
        Assert.Equal(SelectedChatData, selectAnswer.Data);

        var selectedState = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(selectedState);
        Assert.Equal(2, selectedState.Version);
        Assert.Equal(new CheckoutPassStartDate(new DateOnly(2026, 12, 24)), selectedState.Payload.StartDate);

        // Act: confirm start date
        var beforeConfirm = bot.Requests.Count;
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:confirm",
                ChatIdValue,
                UserIdValue,
                updateId: 5,
                messageId: WidgetMessageId),
            ct);

        // Assert: confirmation state, answer, Stars invoice, then old widget removal
        var confirmRequests = bot.Requests.Skip(beforeConfirm).ToArray();
        var confirmEdit = Assert.IsType<EditMessageWidgetDataRequest>(confirmRequests[0]);
        Assert.Equal(ConfirmedChatData, confirmEdit.ChatData);

        var confirmAnswer = Assert.IsType<AnswerWidgetQueryRequest>(confirmRequests[1]);
        Assert.Equal(ConfirmedChatData, confirmAnswer.Data);

        var invoice = Assert.IsType<SendInvoiceRequest>(confirmRequests[2]);
        Assert.Equal("Trivium Pass #4821", invoice.Title);
        Assert.Equal("Week Pass · Starts 24 Dec", invoice.Description);
        Assert.Equal(PaymentPayload, invoice.Payload);
        Assert.Equal(string.Empty, invoice.ProviderToken);
        Assert.Equal("XTR", invoice.Currency);
        var price = Assert.Single(invoice.Prices);
        Assert.Equal("Week Pass", price.Label);
        Assert.Equal(12, price.Amount);

        var deleteWidget = Assert.IsType<DeleteMessageRequest>(confirmRequests[3]);
        Assert.Equal(WidgetMessageId, deleteWidget.MessageId);

        var invoicedState = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(invoicedState);
        Assert.Equal(3, invoicedState.Version);
        Assert.Equal(WidgetMessageId, invoicedState.Payload.InvoiceMessageId);
        Assert.Equal(CheckoutOrderStatus.InvoiceSent, invoicedState.Payload.Status);

        // Act: pre-checkout validation
        var beforeCheckout = bot.Requests.Count;
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreatePreCheckoutQuery(PaymentPayload, "XTR", 12, UserIdValue, updateId: 7),
            ct);

        // Assert: pre-checkout accepted
        var checkout = Assert.IsType<AnswerPreCheckoutQueryRequest>(
            Assert.Single(bot.Requests.Skip(beforeCheckout)));

        Assert.True(checkout.Ok);

        // Act: successful payment message
        var beforePayment = bot.Requests.Count;
        await DispatchAsync(dispatcher, CreateSuccessfulPaymentUpdate(), ct);

        // Assert: paid confirmation is the purchased pass photo and keeps the paid invoice receipt
        var confirmation = Assert.IsType<SendPhotoRequest>(Assert.Single(bot.Requests.Skip(beforePayment)));
        Assert.Equal(
            "✅ Trivium Pass #4821 is ready!\n\n🎫 Week Pass · starts 24 Dec\n🔑 Your pass code: TRIVIUM-4821",
            confirmation.Caption);

        var passPhoto = Assert.IsType<InputFileStream>(confirmation.Photo);
        Assert.Equal("pass-shop-week.webp", passPhoto.FileName);

        var paidState = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(paidState);
        Assert.Equal(4, paidState.Version);
        Assert.Equal(CheckoutOrderStatus.Paid, paidState.Payload.Status);
        Assert.Equal("charge-1", paidState.Payload.TelegramChargeId);
        Assert.Equal(WidgetMessageId, paidState.Payload.InvoiceMessageId);
    }

    [Fact]
    public async Task UnknownCallback_IsAcknowledgedWithoutSendingAMessage()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateCallbackQuery("stale:callback", ChatIdValue, UserIdValue),
            ct);

        // Assert
        var answer = Assert.IsType<AnswerCallbackQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("This button is no longer active.", answer.Text);
    }

    [Fact]
    public async Task ConversationStateRepository_IncrementsVersionAndPreservesCreationTime()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);
        var repository = new CheckoutStateRepository(clock);
        var key = CreatePassKey();
        var order = new CheckoutOrder(
            4821,
            new ChatId(ChatIdValue),
            "week",
            "Week Pass",
            12,
            CheckoutOrderStatus.ChoosingStartDate);

        var ct = TestContext.Current.CancellationToken;

        // Act
        var first = await repository.UpsertAsync(key, order, ct);
        clock.Advance(TimeSpan.FromMinutes(1));
        var next = order with
        {
            StartDate = new CheckoutPassStartDate(new DateOnly(2026, 12, 24))
        };

        var second = await repository.UpsertAsync(key, next, ct);
        var exists = await repository.ExistsAsync(key, ct);
        var loaded = await repository.FindAsync(key, ct);
        var deleted = await repository.DeleteAsync(key, ct);
        var missing = await repository.FindAsync(key, ct);

        // Assert
        Assert.Equal(1, first.Version);
        Assert.Equal(now, first.CreatedAt);
        Assert.Equal(now, first.UpdatedAt);
        Assert.Equal(2, second.Version);
        Assert.Equal(now, second.CreatedAt);
        Assert.Equal(now.AddMinutes(1), second.UpdatedAt);
        Assert.True(exists);
        Assert.Equal(second, loaded);
        Assert.True(deleted);
        Assert.Null(missing);
    }

    [Fact]
    public async Task ChoosingDayPass_UsesMenuStarsPriceInInvoice()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply(messageId: WidgetMessageId));
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateCallbackQuery("pass:item:day", ChatIdValue, UserIdValue),
            ct);

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:select:2026-12-24",
                ChatIdValue,
                UserIdValue,
                updateId: 3,
                messageId: WidgetMessageId),
            ct);

        var beforeConfirm = bot.Requests.Count;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:confirm",
                ChatIdValue,
                UserIdValue,
                updateId: 4,
                messageId: WidgetMessageId),
            ct);

        // Assert
        var invoice = Assert.IsType<SendInvoiceRequest>(
            Assert.Single(bot.Requests.Skip(beforeConfirm).OfType<SendInvoiceRequest>()));

        Assert.Equal("Trivium Pass #4821", invoice.Title);
        Assert.Equal("Day Pass · Starts 24 Dec", invoice.Description);
        Assert.Equal("XTR", invoice.Currency);
        Assert.Equal(string.Empty, invoice.ProviderToken);
        var price = Assert.Single(invoice.Prices);
        Assert.Equal("Day Pass", price.Label);
        Assert.Equal(5, price.Amount);
    }

    [Fact]
    public async Task WidgetQuery_ForExpiredPicker_AnswersWithErrorWithoutEditing()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery("date:confirm", ChatIdValue, UserIdValue, updateId: 3, messageId: 99),
            ct);

        // Assert
        var answer = Assert.IsType<AnswerWidgetQueryRequest>(Assert.Single(bot.Requests));
        Assert.Contains("expired", answer.Data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WidgetQuery_WithUnknownData_AnswersWithError()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply(messageId: WidgetMessageId));
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateCallbackQuery("pass:item:week", ChatIdValue, UserIdValue),
            ct);

        var before = bot.Requests.Count;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:select:2026-12-19",
                ChatIdValue,
                UserIdValue,
                updateId: 4,
                messageId: WidgetMessageId),
            ct);

        // Assert
        var answer = Assert.IsType<AnswerWidgetQueryRequest>(Assert.Single(bot.Requests.Skip(before)));
        Assert.Contains("not available", answer.Data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WidgetQuery_WithUnknownAction_AnswersWithUnknownRequestError()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:unknown",
                ChatIdValue,
                UserIdValue,
                updateId: 3,
                messageId: WidgetMessageId),
            ct);

        // Assert
        var answer = Assert.IsType<AnswerWidgetQueryRequest>(Assert.Single(bot.Requests));
        Assert.Contains("Unknown start-date request.", answer.Data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WidgetQuery_Sync_AnswersWithCurrentCalendarStateWithoutEditing()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply(messageId: WidgetMessageId));
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateCallbackQuery("pass:item:week", ChatIdValue, UserIdValue),
            ct);

        var before = bot.Requests.Count;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:sync",
                ChatIdValue,
                UserIdValue,
                updateId: 4,
                messageId: WidgetMessageId),
            ct);

        // Assert
        var answer = Assert.IsType<AnswerWidgetQueryRequest>(Assert.Single(bot.Requests.Skip(before)));
        Assert.Equal(InitialChatData, answer.Data);
    }

    [Fact]
    public async Task Cancel_AfterInvoice_MakesPreCheckoutReject()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply(messageId: WidgetMessageId));
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateCallbackQuery("pass:item:week", ChatIdValue, UserIdValue),
            ct);

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:select:2026-12-24",
                ChatIdValue,
                UserIdValue,
                updateId: 3,
                messageId: WidgetMessageId),
            ct);

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateWidgetQuery(
                "date:confirm",
                ChatIdValue,
                UserIdValue,
                updateId: 4,
                messageId: WidgetMessageId),
            ct);

        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateMessage("/cancel", ChatIdValue, UserIdValue, updateId: 6),
            ct);

        var beforeCheckout = bot.Requests.Count;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreatePreCheckoutQuery(PaymentPayload, "XTR", 12, UserIdValue, updateId: 7),
            ct);

        // Assert
        var rejected = Assert.IsType<AnswerPreCheckoutQueryRequest>(
            Assert.Single(bot.Requests.Skip(beforeCheckout)));

        Assert.False(rejected.Ok);
        Assert.Contains("no longer available", rejected.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FulfillPass_WithoutOrder_RefundsPayment()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);
        var loggerProvider = new CapturingLoggerProvider();

        await using var provider = CreateProvider(loggerProvider: loggerProvider);
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await DispatchAsync(dispatcher, CreateSuccessfulPaymentUpdate(), ct);

        // Assert
        var refund = Assert.IsType<RefundStarPaymentRequest>(Assert.Single(bot.Requests));

        Assert.Equal(UserIdValue, refund.UserId);
        Assert.Equal("charge-1", refund.TelegramPaymentChargeId);
        Assert.Contains(loggerProvider.Entries, entry =>
            entry.Contains("Warning", StringComparison.Ordinal)
            && entry.Contains("PaymentOrderMissing", StringComparison.Ordinal)
            && entry.Contains(
                "Rejected successful payment: no active pass order exists.",
                StringComparison.Ordinal));

        Assert.Contains(loggerProvider.Entries, entry =>
            entry.Contains("Information", StringComparison.Ordinal)
            && entry.Contains("PaymentRefunded", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FulfillPass_WithMismatchedAmount_RefundsPaymentAndMarksOrderRefunded()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);
        var loggerProvider = new CapturingLoggerProvider();

        await using var provider = CreateProvider(loggerProvider: loggerProvider);
        var repository = provider.GetRequiredService<CheckoutStateRepository>();
        var order = new CheckoutOrder(
            4821,
            new ChatId(ChatIdValue),
            "week",
            "Week Pass",
            12,
            CheckoutOrderStatus.InvoiceSent,
            WidgetMessageId: WidgetMessageId);

        var ct = TestContext.Current.CancellationToken;

        await repository.UpsertAsync(CreatePassKey(), order, ct);

        var dispatcher = CreateDispatcher(provider, bot);

        // Act
        await DispatchAsync(dispatcher, CreateSuccessfulPaymentUpdate(totalAmount: 11), ct);

        // Assert
        var refund = Assert.IsType<RefundStarPaymentRequest>(Assert.Single(bot.Requests));

        Assert.Equal(UserIdValue, refund.UserId);
        Assert.Equal("charge-1", refund.TelegramPaymentChargeId);
        Assert.Contains(loggerProvider.Entries, entry =>
            entry.Contains("Warning", StringComparison.Ordinal)
            && entry.Contains("PaymentAmountMismatch", StringComparison.Ordinal)
            && entry.Contains(
                "Rejected successful payment for pass #4821: received 11, expected 12 Stars.",
                StringComparison.Ordinal));

        Assert.Contains(loggerProvider.Entries, entry =>
            entry.Contains("Information", StringComparison.Ordinal)
            && entry.Contains("PaymentRefunded", StringComparison.Ordinal));

        var state = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(state);
        Assert.Equal(CheckoutOrderStatus.Refunded, state.Payload.Status);
        Assert.Equal("charge-1", state.Payload.TelegramChargeId);
        Assert.Equal(2, state.Version);

        // Act: redelivered successful payment after the refund
        await DispatchAsync(dispatcher, CreateSuccessfulPaymentUpdate(totalAmount: 11), ct);

        // Assert: no second refund and the state is unchanged
        Assert.Single(bot.Requests);

        var retriedState = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(retriedState);
        Assert.Equal(CheckoutOrderStatus.Refunded, retriedState.Payload.Status);
        Assert.Equal(2, retriedState.Version);
    }

    [Fact]
    public async Task FulfillPass_WithMismatchedPayload_RefundsOnceWithoutOverwritingOrder()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var provider = CreateProvider();
        var repository = provider.GetRequiredService<CheckoutStateRepository>();
        var order = new CheckoutOrder(
            4821,
            new ChatId(ChatIdValue),
            "week",
            "Week Pass",
            12,
            CheckoutOrderStatus.InvoiceSent,
            WidgetMessageId: WidgetMessageId);

        var ct = TestContext.Current.CancellationToken;

        await repository.UpsertAsync(CreatePassKey(), order, ct);

        var dispatcher = CreateDispatcher(provider, bot);

        // Act
        await DispatchAsync(
            dispatcher,
            CreateSuccessfulPaymentUpdate(invoicePayload: "pass:9999"),
            ct);

        // Assert
        var refund = Assert.IsType<RefundStarPaymentRequest>(Assert.Single(bot.Requests));

        Assert.Equal("charge-1", refund.TelegramPaymentChargeId);

        var state = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(state);
        Assert.Equal(CheckoutOrderStatus.InvoiceSent, state.Payload.Status);
        Assert.Equal(1, state.Version);

        // Act: redelivered successful payment for the mismatched payload
        await DispatchAsync(
            dispatcher,
            CreateSuccessfulPaymentUpdate(invoicePayload: "pass:9999"),
            ct);

        // Assert: the refund claim suppresses a second refund
        Assert.Single(bot.Requests);
    }

    [Fact]
    public async Task FulfillPass_WhenOrderIsAlreadyPaid_DoesNotRefund()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var provider = CreateProvider();
        var repository = provider.GetRequiredService<CheckoutStateRepository>();
        var order = new CheckoutOrder(
            4821,
            new ChatId(ChatIdValue),
            "week",
            "Week Pass",
            12,
            CheckoutOrderStatus.Paid,
            WidgetMessageId: WidgetMessageId,
            TelegramChargeId: "charge-1");

        var ct = TestContext.Current.CancellationToken;

        await repository.UpsertAsync(CreatePassKey(), order, ct);

        var dispatcher = CreateDispatcher(provider, bot);

        // Act
        await DispatchAsync(dispatcher, CreateSuccessfulPaymentUpdate(), ct);

        // Assert
        Assert.Empty(bot.Requests);

        var state = await repository.FindAsync(CreatePassKey(), ct);
        Assert.NotNull(state);
        Assert.Equal(CheckoutOrderStatus.Paid, state.Payload.Status);
        Assert.Equal(1, state.Version);
    }

    [Fact]
    public async Task PreCheckout_WithMismatchedPayload_LogsWarningAndRejectsWithoutLoggingPayload()
    {
        // Arrange
        const string wrongPayload = "pass:9999";
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);
        var loggerProvider = new CapturingLoggerProvider();

        await using var provider = CreateProvider(loggerProvider: loggerProvider);
        var repository = provider.GetRequiredService<CheckoutStateRepository>();
        var order = new CheckoutOrder(
            4821,
            new ChatId(ChatIdValue),
            "week",
            "Week Pass",
            12,
            CheckoutOrderStatus.InvoiceSent,
            WidgetMessageId: WidgetMessageId);

        var ct = TestContext.Current.CancellationToken;

        await repository.UpsertAsync(CreatePassKey(), order, ct);

        var dispatcher = CreateDispatcher(provider, bot);

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreatePreCheckoutQuery(wrongPayload, "XTR", 12, UserIdValue, updateId: 7),
            ct);

        // Assert
        var rejected = Assert.IsType<AnswerPreCheckoutQueryRequest>(Assert.Single(bot.Requests));

        Assert.False(rejected.Ok);

        var entry = Assert.Single(loggerProvider.Entries);

        Assert.Contains("Warning", entry, StringComparison.Ordinal);
        Assert.Contains("PaymentPayloadMismatch", entry, StringComparison.Ordinal);
        Assert.Contains(
            "Rejected pre-checkout query for pass #4821: invoice payload does not match.",
            entry,
            StringComparison.Ordinal);

        Assert.DoesNotContain(wrongPayload, entry, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PaymentSupport_RepliesWithHelp()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply());

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await DispatchAsync(
            dispatcher,
            UpdateBuilder.CreateMessage("/paysupport", ChatIdValue, UserIdValue, updateId: 3),
            ct);

        // Assert
        var reply = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));
        Assert.Equal(
            "For help with a Stars payment, contact the shop owner and include your pass number.",
            reply.Text);
    }

    private static CheckoutConversationStateKey CreatePassKey()
    {
        return new CheckoutConversationStateKey(
            new BotId(BotId),
            new UserId(UserIdValue),
            ChatId: null,
            CheckoutConversationStateName.Pass);
    }

    private static string RenderPassStartDateWidget()
    {
        return CheckoutStartDateWidget.Render();
    }

    private static Update CreateSuccessfulPaymentUpdate(
        string invoicePayload = PaymentPayload,
        string currency = "XTR",
        int totalAmount = 12)
    {
        var payment = new SuccessfulPayment
        {
            Currency = currency,
            TotalAmount = totalAmount,
            InvoicePayload = invoicePayload,
            TelegramPaymentChargeId = "charge-1",
            ProviderPaymentChargeId = "provider-charge-1"
        };

        var message = new Message
        {
            Id = 60,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = ChatIdValue,
                Type = ChatType.Private,
                FirstName = "Alex"
            },
            From = new User
            {
                Id = UserIdValue,
                IsBot = false,
                FirstName = "Alex"
            },
            SuccessfulPayment = payment
        };

        return new Update
        {
            Id = 8,
            Message = message
        };
    }

    private static async Task DispatchAsync(
        TriviumDispatcher dispatcher,
        Update update,
        CancellationToken ct)
    {
        var result = await dispatcher.DispatchAsync(new BotId(BotId), update, ct);

        Assert.Equal(DispatchResult.Dispatched, result);
    }

    private static ServiceProvider CreateProvider(
        TimeProvider? timeProvider = null,
        ILoggerProvider? loggerProvider = null)
    {
        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            if (loggerProvider is not null)
            {
                builder.AddProvider(loggerProvider);
            }
        });

        services.AddSingleton(
            Options.Create(
                new CheckoutOptions
                {
                    Token = "100:local-token"
                }));

        services.AddSingleton(timeProvider ?? new FakeTimeProvider(_fixedNow));
        services.AddSingleton<CheckoutStateRepository>();
        services.AddSingleton<CheckoutPassTierRepository>();
        services.AddSingleton<CheckoutMessageCleanupService>();
        CheckoutApplication.RegisterServices(services);

        return services.BuildServiceProvider();
    }

    private static TriviumDispatcher CreateDispatcher(ServiceProvider provider, FakeTelegramBotClient bot)
    {
        var table = CheckoutApplication.CreateRouteTable();
        var invoker = CheckoutApplication.CreateHandlerInvoker();
        var bots = new Dictionary<BotId, ITelegramBotClient>
        {
            [new BotId(BotId)] = bot
        };

        return new TriviumDispatcher(
            table,
            bots,
            invoker,
            provider.GetRequiredService<IServiceScopeFactory>(),
            [],
            []);
    }

    private static Message CreateReply(int messageId = 20)
    {
        return new Message
        {
            Id = messageId,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = ChatIdValue,
                Type = ChatType.Private,
                FirstName = "Alex"
            },
            From = new User
            {
                Id = UserIdValue,
                IsBot = false,
                FirstName = "Alex"
            }
        };
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly List<string> _entries = [];

        internal IReadOnlyList<string> Entries => _entries;

        public ILogger CreateLogger(string categoryName)
        {
            return new CapturingLogger(categoryName, _entries);
        }

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(string categoryName, List<string> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var message = formatter(state, exception);

                entries.Add($"{logLevel} {categoryName} {eventId.Name}: {message}");
            }
        }
    }
}
