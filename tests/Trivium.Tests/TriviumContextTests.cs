using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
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

        var update = new Update
        {
            Id = 1,
            CallbackQuery = callback
        };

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
    public async Task AnswerAsync_AnswersTheCallbackQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateCallbackQuery());
        var bot = (FakeTelegramBotClient)context.Bot;
        bot.Enqueue(true);

        // Act
        await context.AnswerAsync("done", CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerCallbackQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("callback", request.CallbackQueryId);
        Assert.Equal("done", request.Text);
    }

    [Fact]
    public async Task AnswerAsync_WhenTheUpdateIsNotACallback_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerAsync("done", CancellationToken.None));

        // Assert
        Assert.Contains("not a callback", exception.Message);
    }

    private static TriviumContext CreateContext(Update update, RouteMatch? match = null)
    {
        var bot = new FakeTelegramBotClient();
        var services = new EmptyServiceProvider();

        return new TriviumContext(CreateEnvelope(update), bot, services, CancellationToken.None, match);
    }

    private static UpdateEnvelope CreateEnvelope(Update update)
    {
        return UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, DateTimeOffset.UnixEpoch);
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
}
