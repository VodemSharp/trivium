using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.InlineQueryResults;
using Telegram.Bot.Types.Payments;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing;
using Trivium.Updates;

namespace Trivium.Tests;

public sealed class TriviumContextTests
{
    [Fact]
    public void TriviumContext_WhenEnvelopeIsNull_Throws()
    {
        // Arrange
        var bot = new FakeTelegramBotClient();
        var services = new EmptyServiceProvider();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new TriviumContext(null!, bot, services, CancellationToken.None));

        // Assert
        Assert.Equal("envelope", exception.ParamName);
    }

    [Fact]
    public void TriviumContext_WhenBotIsNull_Throws()
    {
        // Arrange
        var envelope = CreateEnvelope(UpdateBuilder.CreateMessage());
        var services = new EmptyServiceProvider();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new TriviumContext(envelope, null!, services, CancellationToken.None));

        // Assert
        Assert.Equal("bot", exception.ParamName);
    }

    [Fact]
    public void TriviumContext_WhenServicesIsNull_Throws()
    {
        // Arrange
        var envelope = CreateEnvelope(UpdateBuilder.CreateMessage());
        var bot = new FakeTelegramBotClient();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new TriviumContext(envelope, bot, null!, CancellationToken.None));

        // Assert
        Assert.Equal("services", exception.ParamName);
    }

    [Fact]
    public void Match_WhenNoneWasGiven_LeavesRoutingValuesEmpty()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Assert
        Assert.Null(context.Match);
        Assert.Equal(0, context.Parameters.Count);
        Assert.True(context.Arguments.IsEmpty);
    }

    [Fact]
    public void Match_WhenGiven_ExposesItsParameters()
    {
        // Arrange
        var update = UpdateBuilder.CreateCallbackQuery("menu:settings");
        var route = new CallbackQueryRoute("menu:{section}");
        var matcher = new RouteMatcher(TriviumRouteTable.Create([route]));
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:settings");
        var context = CreateContext(update, match);

        // Assert
        Assert.Same(match, context.Match);
        Assert.True(context.Parameters.TryGet("section", out var section));
        Assert.Equal("settings", section);
        Assert.True(context.Arguments.IsEmpty);
    }

    [Fact]
    public void Items_AcceptsValuesForLaterStages()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());
        var key = new object();

        // Act
        context.Items[key] = "value";

        // Assert
        Assert.Equal("value", context.Items[key]);
    }

    [Fact]
    public async Task SendAsync_SendsTheTextToTheUpdateChat()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7));
        var bot = (FakeTelegramBotClient)context.Bot;
        var sent = CreateMessage(chatId: 7, messageId: 10);
        bot.Enqueue(sent);

        // Act
        var actual = await context.SendAsync("hi", CancellationToken.None);

        // Assert
        Assert.Same(sent, actual);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId.Identifier);
        Assert.Equal("hi", request.Text);
    }

    [Fact]
    public async Task SendAsync_WhenTheUpdateHasNoChat_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SendAsync("hi", CancellationToken.None));

        // Assert
        Assert.Contains("no chat", exception.Message);
    }

    [Fact]
    public async Task SendAsync_WhenTelegramRejectsTheRequest_PropagatesTheApiException()
    {
        // Arrange
        var failure = new ApiRequestException("Forbidden: bot was blocked by the user", 403);
        var bot = new ThrowingBotClient(failure);
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7), bot: bot);

        // Act
        var actual = await Assert.ThrowsAsync<ApiRequestException>(
            () => context.SendAsync("hi", CancellationToken.None));

        // Assert
        Assert.Same(failure, actual);
    }

    [Fact]
    public async Task ReplyAsync_SetsReplyParametersToTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(CreateMessage(chatId: 7, messageId: 11));

        // Act
        await context.ReplyAsync("hi", CancellationToken.None);

        // Assert
        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId.Identifier);
        Assert.Equal(5, request.ReplyParameters?.MessageId);
    }

    [Fact]
    public async Task ReplyAsync_WhenTheUpdateIsACallbackQuery_RepliesToItsMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateCallbackQuery(chatId: 7));
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(CreateMessage(chatId: 7, messageId: 11));

        // Act
        await context.ReplyAsync("hi", CancellationToken.None);

        // Assert
        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId.Identifier);
        Assert.Equal(1, request.ReplyParameters?.MessageId);
    }

    [Fact]
    public async Task ReplyAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePollAnswer());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.ReplyAsync("hi", CancellationToken.None));

        // Assert
        Assert.Contains("no message", exception.Message);
    }

    [Fact]
    public async Task EditAsync_EditsTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.Bot;
        var edited = CreateMessage(chatId: 7, messageId: 5);
        bot.Enqueue(edited);

        // Act
        var actual = await context.EditAsync("new", CancellationToken.None);

        // Assert
        Assert.Same(edited, actual);

        var request = Assert.IsType<EditMessageTextRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId.Identifier);
        Assert.Equal(5, request.MessageId);
        Assert.Equal("new", request.Text);
    }

    [Fact]
    public async Task EditAsync_WhenTheCallbackReportsAnInlineMessage_EditsTheInlineMessage()
    {
        // Arrange
        var update = CreateInlineCallbackUpdate();
        var context = CreateContext(update);
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        var actual = await context.EditAsync("new", CancellationToken.None);

        // Assert
        Assert.Null(actual);

        var request = Assert.IsType<EditInlineMessageTextRequest>(Assert.Single(bot.Requests));
        Assert.Equal("inline", request.InlineMessageId);
        Assert.Equal("new", request.Text);
    }

    [Fact]
    public async Task EditAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePollAnswer());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.EditAsync("new", CancellationToken.None));

        // Assert
        Assert.Contains("no message", exception.Message);
    }

    [Fact]
    public async Task DeleteAsync_DeletesTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.DeleteAsync(CancellationToken.None);

        // Assert
        var request = Assert.IsType<DeleteMessageRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId.Identifier);
        Assert.Equal(5, request.MessageId);
    }

    [Fact]
    public async Task DeleteAsync_WhenTheUpdateIsACallbackQuery_DeletesItsMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateCallbackQuery(chatId: 7));
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.DeleteAsync(CancellationToken.None);

        // Assert
        var request = Assert.IsType<DeleteMessageRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId.Identifier);
        Assert.Equal(1, request.MessageId);
    }

    [Fact]
    public async Task DeleteAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePollAnswer());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.DeleteAsync(CancellationToken.None));

        // Assert
        Assert.Contains("no message", exception.Message);
    }

    [Fact]
    public async Task AnswerCallbackAsync_AnswersTheCallbackQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateCallbackQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.AnswerCallbackAsync("done", CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerCallbackQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("callback", request.CallbackQueryId);
        Assert.Equal("done", request.Text);
        Assert.False(request.ShowAlert);
    }

    [Fact]
    public async Task AnswerCallbackAsync_WhenShowAlertIsRequested_SetsShowAlert()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateCallbackQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.AnswerCallbackAsync("Blocked", showAlert: true, CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerCallbackQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("Blocked", request.Text);
        Assert.True(request.ShowAlert);
    }

    [Fact]
    public async Task AnswerCallbackAsync_WhenTheUpdateIsNotACallback_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerCallbackAsync("done", CancellationToken.None));

        // Assert
        Assert.Contains("not a callback", exception.Message);
    }

    [Fact]
    public async Task AnswerInlineAsync_AnswersTheInlineQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        InlineQueryResult result = new InlineQueryResultArticle(
            "result",
            "Result",
            new InputTextMessageContent("text"));

        // Act
        await context.AnswerInlineAsync([result], CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerInlineQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("inline", request.InlineQueryId);
        Assert.Same(result, Assert.Single(request.Results));
    }

    [Fact]
    public async Task AnswerInlineAsync_WhenTheUpdateIsNotAnInlineQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        InlineQueryResult result = new InlineQueryResultArticle(
            "result",
            "Result",
            new InputTextMessageContent("text"));

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerInlineAsync([result], CancellationToken.None));

        // Assert
        Assert.Contains("not an inline query", exception.Message);
    }

    [Fact]
    public async Task AnswerShippingAsync_WithOptions_AnswersSuccessfully()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateShippingQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        var option = new ShippingOption
        {
            Id = "express",
            Title = "Express",
            Prices =
            [
                new LabeledPrice
                {
                    Label = "Express",
                    Amount = 100
                }
            ]
        };

        // Act
        await context.AnswerShippingAsync([option], CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerShippingQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("shipping", request.ShippingQueryId);
        Assert.True(request.Ok);
        Assert.Same(option, Assert.Single(request.ShippingOptions ?? []));
    }

    [Fact]
    public async Task AnswerShippingAsync_WithAnError_AnswersWithTheErrorMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateShippingQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.AnswerShippingAsync("Delivery unavailable", CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerShippingQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("shipping", request.ShippingQueryId);
        Assert.False(request.Ok);
        Assert.Equal("Delivery unavailable", request.ErrorMessage);
    }

    [Fact]
    public async Task AnswerShippingAsync_WhenTheUpdateIsNotAShippingQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerShippingAsync("Delivery unavailable", CancellationToken.None));

        // Assert
        Assert.Contains("not a shipping query", exception.Message);
    }

    [Fact]
    public async Task AnswerPreCheckoutAsync_AnswersSuccessfully()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePreCheckoutQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.AnswerPreCheckoutAsync(CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerPreCheckoutQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("checkout", request.PreCheckoutQueryId);
        Assert.True(request.Ok);
    }

    [Fact]
    public async Task AnswerPreCheckoutAsync_WithAnError_AnswersWithTheErrorMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePreCheckoutQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.AnswerPreCheckoutAsync("Out of stock", CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerPreCheckoutQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("checkout", request.PreCheckoutQueryId);
        Assert.False(request.Ok);
        Assert.Equal("Out of stock", request.ErrorMessage);
    }

    [Fact]
    public async Task AnswerPreCheckoutAsync_WhenTheUpdateIsNotAPreCheckoutQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerPreCheckoutAsync(CancellationToken.None));

        // Assert
        Assert.Contains("not a pre-checkout query", exception.Message);
    }

    [Fact]
    public async Task AnswerGuestAsync_AnswersTheGuestQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateGuestMessage());
        var bot = (FakeTelegramBotClient)context.Bot;
        var sent = new SentGuestMessage
        {
            InlineMessageId = "inline-sent"
        };

        bot.Enqueue(sent);

        InlineQueryResult result = new InlineQueryResultArticle(
            "result",
            "Result",
            new InputTextMessageContent("text"));

        // Act
        var actual = await context.AnswerGuestAsync(result, CancellationToken.None);

        // Assert
        Assert.Same(sent, actual);

        var request = Assert.IsType<AnswerGuestQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("guest-query", request.GuestQueryId);
        Assert.Same(result, request.Result);
    }

    [Fact]
    public async Task AnswerGuestAsync_WhenTheUpdateIsNotAGuestMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        InlineQueryResult result = new InlineQueryResultArticle(
            "result",
            "Result",
            new InputTextMessageContent("text"));

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerGuestAsync(result, CancellationToken.None));

        // Assert
        Assert.Contains("no guest query", exception.Message);
    }

    private static TriviumContext CreateContext(
        Update update,
        RouteMatch? match = null,
        ITelegramBotClient? bot = null)
    {
        var services = new EmptyServiceProvider();

        return new TriviumContext(
            CreateEnvelope(update),
            bot ?? new FakeTelegramBotClient(),
            services,
            CancellationToken.None,
            match);
    }

    private static UpdateEnvelope CreateEnvelope(Update update)
    {
        return UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, DateTimeOffset.UnixEpoch);
    }

    private static Update CreateInlineCallbackUpdate()
    {
        var user = new User
        {
            Id = 9,
            FirstName = "Tester",
            IsBot = false
        };

        var callback = new CallbackQuery
        {
            Id = "callback",
            From = user,
            InlineMessageId = "inline",
            Data = "menu"
        };

        return new Update
        {
            Id = 1,
            CallbackQuery = callback
        };
    }

    private static Message CreateMessage(long chatId, int messageId)
    {
        var chat = new Chat
        {
            Id = chatId,
            Type = ChatType.Private,
            FirstName = "Tester"
        };

        return new Message
        {
            Id = messageId,
            Chat = chat
        };
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            return null;
        }
    }

    private sealed class ThrowingBotClient : ITelegramBotClient
    {
        private readonly Exception _failure;

        public long BotId => 1;
        public bool LocalBotServer => false;
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
        public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();

        event AsyncEventHandler<ApiRequestEventArgs>? ITelegramBotClient.OnMakingApiRequest
        {
            add { }
            remove { }
        }

        event AsyncEventHandler<ApiResponseEventArgs>? ITelegramBotClient.OnApiResponseReceived
        {
            add { }
            remove { }
        }

        internal ThrowingBotClient(Exception failure)
        {
            _failure = failure;
        }

        public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
        {
            return Task.FromException<T>(_failure);
        }

        public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
        {
            return Task.FromException(_failure);
        }

        public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
        {
            return Task.FromException(_failure);
        }

        public Task<bool> TestApi(CancellationToken ct)
        {
            return Task.FromException<bool>(_failure);
        }
    }
}
