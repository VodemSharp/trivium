using Telegram.Bot.Requests;
using Telegram.Bot.Types.Enums;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;

using static Trivium.Tests.Utilities.ContextTestSupport;

namespace Trivium.Tests.Scenarios.Core.Context;

public sealed class TriviumContextHtmlTests
{
    [Fact]
    public async Task SendHtmlAsync_SendsHtmlToTheUpdateChat()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7));
        var bot = (FakeTelegramBotClient)context.BotClient;
        var sent = CreateMessage(chatId: 7, messageId: 10);
        bot.Enqueue(sent);

        // Act
        var actual = await context.SendHtmlAsync("<b>hi</b>", CancellationToken.None);

        // Assert
        Assert.Same(sent, Assert.Single(actual));

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Equal("<b>hi</b>", request.Text);
        Assert.Equal(ParseMode.Html, request.ParseMode);
    }

    [Fact]
    public async Task SendHtmlAsync_WhenTheUpdateHasNoChat_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SendHtmlAsync("<b>hi</b>", CancellationToken.None));

        // Assert
        Assert.Contains("no chat", exception.Message);
    }

    [Fact]
    public async Task SendHtmlAsync_WhenHtmlIsNull_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => context.SendHtmlAsync(null!, CancellationToken.None));

        // Assert
        Assert.Equal("html", exception.ParamName);
    }

    [Fact]
    public async Task SendHtmlAsync_WhenCancellationIsRequested_ThrowsBeforeSending()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());
        using var source = new CancellationTokenSource();

        await source.CancelAsync();

        // Act
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => context.SendHtmlAsync("<b>hi</b>", source.Token));

        // Assert
        Assert.NotEmpty(exception.Message);
        Assert.Empty(((FakeTelegramBotClient)context.BotClient).Requests);
    }

    [Fact]
    public async Task EditHtmlAsync_EditsTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        var edited = CreateMessage(chatId: 7, messageId: 5);
        bot.Enqueue(edited);

        // Act
        var actual = await context.EditHtmlAsync("<b>new</b>", CancellationToken.None);

        // Assert
        Assert.Same(edited, actual);

        var request = Assert.IsType<EditMessageTextRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Equal(5, request.MessageId);
        Assert.Equal("<b>new</b>", request.Text);
        Assert.Equal(ParseMode.Html, request.ParseMode);
    }

    [Fact]
    public async Task EditHtmlAsync_WhenTheCallbackReportsAnInlineMessage_EditsTheInlineMessage()
    {
        // Arrange
        var context = CreateContext(CreateInlineCallbackUpdate());
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        var actual = await context.EditHtmlAsync("<b>new</b>", CancellationToken.None);

        // Assert
        Assert.Null(actual);

        var request = Assert.IsType<EditInlineMessageTextRequest>(Assert.Single(bot.Requests));
        Assert.Equal("inline", request.InlineMessageId);
        Assert.Equal("<b>new</b>", request.Text);
        Assert.Equal(ParseMode.Html, request.ParseMode);
    }

    [Fact]
    public async Task EditHtmlAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePollAnswer());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.EditHtmlAsync("<b>new</b>", CancellationToken.None));

        // Assert
        Assert.Contains("no message", exception.Message);
    }

    [Fact]
    public async Task EditHtmlAsync_WhenCancellationIsRequested_ThrowsBeforeEditing()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());
        using var source = new CancellationTokenSource();

        await source.CancelAsync();

        // Act
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => context.EditHtmlAsync("<b>new</b>", source.Token));

        // Assert
        Assert.NotEmpty(exception.Message);
        Assert.Empty(((FakeTelegramBotClient)context.BotClient).Requests);
    }
}
