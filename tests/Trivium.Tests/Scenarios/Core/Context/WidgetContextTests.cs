using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using static Trivium.Tests.Utilities.ContextTestSupport;

namespace Trivium.Tests.Scenarios.Core.Context;

public sealed class WidgetContextTests
{
    [Fact]
    public async Task AnswerWidgetAsync_ForWidgetQuery_AnswersTheQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateWidgetQuery("widget:sync", chatId: 7, userId: 9, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.AnswerWidgetAsync("{\"ok\":true}", CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerWidgetQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("widget-query", request.WidgetQueryId);
        Assert.Equal("{\"ok\":true}", request.Data);
    }

    [Fact]
    public async Task AnswerWidgetAsync_ForSharedWidgetQuery_AnswersTheSharedQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateSharedWidgetQuery(userId: 9));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.AnswerWidgetAsync(null, CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerWidgetQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("shared-widget-query", request.WidgetQueryId);
        Assert.Null(request.Data);
    }

    [Fact]
    public async Task AnswerWidgetAsync_WhenTheUpdateIsNotAWidgetQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerWidgetAsync(null, CancellationToken.None));

        // Assert
        Assert.Contains("not a widget query", exception.Message);
    }

    [Fact]
    public async Task EditWidgetDataAsync_ForMessageWidget_EditsChatAndPublicData()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateWidgetQuery(chatId: 7, userId: 9, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);
        bot.Enqueue(CreateMessage(chatId: 7, messageId: 5));

        // Act
        await context.EditWidgetDataAsync("public", "chat", CancellationToken.None);

        // Assert
        var request = Assert.IsType<EditMessageWidgetDataRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Equal(5, request.MessageId);
        Assert.Equal("public", request.PublicData);
        Assert.Equal("chat", request.ChatData);
    }

    [Fact]
    public async Task EditWidgetDataAsync_ForInlineWidget_EditsTheInlineMessage()
    {
        // Arrange
        var query = new WidgetQuery
        {
            Id = "widget-query",
            From = new User
            {
                Id = 9,
                IsBot = false,
                FirstName = "Tester"
            },
            InlineMessageId = "inline-widget",
            ChatInstance = "chat-instance",
            Type = new WidgetQueryTypeData(),
            Data = "widget:sync"
        };

        var update = new Update
        {
            Id = 1,
            WidgetQuery = query
        };

        var context = CreateContext(update);
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);
        bot.Enqueue(CreateMessage(chatId: 7, messageId: 5));

        // Act
        await context.EditWidgetDataAsync(publicData: null, chatData: "chat", CancellationToken.None);

        // Assert
        var request = Assert.IsType<EditInlineMessageWidgetDataRequest>(Assert.Single(bot.Requests));
        Assert.Equal("inline-widget", request.InlineMessageId);
        Assert.Null(request.PublicData);
        Assert.Equal("chat", request.ChatData);
    }

    [Fact]
    public async Task EditWidgetDataAsync_WhenTheUpdateIsNotAWidgetQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateSharedWidgetQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.EditWidgetDataAsync(null, "chat", CancellationToken.None));

        // Assert
        Assert.Contains("not a widget query from a message", exception.Message);
    }
}
