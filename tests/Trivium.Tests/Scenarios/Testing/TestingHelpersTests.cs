using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Testing;

public sealed class TestingHelpersTests
{
    [Fact]
    public void CreateMessage_ProducesResolvableUpdate()
    {
        // Arrange
        var update = UpdateBuilder.CreateMessage(chatId: 7, userId: 9, updateId: 3);

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        var actor = Assert.IsType<UserActor>(envelope.Actor);

        Assert.Equal(UpdateKind.Message, envelope.Kind);
        Assert.Equal(9, actor.UserId.Value);
        Assert.Equal(7, envelope.Chat?.Id);
    }

    [Fact]
    public void CreateEditedMessage_ProducesResolvableUpdate()
    {
        // Arrange
        var update = UpdateBuilder.CreateEditedMessage(text: "/edited");

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        Assert.Equal(UpdateKind.EditedMessage, envelope.Kind);
        Assert.Equal("/edited", update.EditedMessage?.Text);
    }

    [Fact]
    public void CreateChannelPost_ProducesResolvableUpdate()
    {
        // Arrange
        var update = UpdateBuilder.CreateChannelPost(channelId: -1002);

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        var actor = Assert.IsType<ChatActor>(envelope.Actor);

        Assert.Equal(UpdateKind.ChannelPost, envelope.Kind);
        Assert.Equal(-1002, actor.ChatId.Value);
        Assert.Equal(-1002, envelope.Chat?.Id);
    }

    [Fact]
    public async Task SendMessage_RecordsRequestAndReturnsQueuedResponse()
    {
        // Arrange
        var client = new FakeTelegramBotClient();
        var expected = new Message
        {
            Id = 1,
            Chat = new Chat
            {
                Id = 1,
                Type = ChatType.Private,
                FirstName = "Tester"
            },
            Text = "pong"
        };

        client.Enqueue(expected);

        // Act
        var actual = await client.SendMessage(1L, "ping", cancellationToken: CancellationToken.None);

        // Assert
        Assert.Same(expected, actual);

        var request = Assert.Single(client.Requests.OfType<SendMessageRequest>());

        Assert.Equal("ping", request.Text);
    }

    [Fact]
    public async Task SendMessage_WhenNoResponseIsQueued_Throws()
    {
        // Arrange
        var client = new FakeTelegramBotClient();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => client.SendMessage(1L, "ping", cancellationToken: CancellationToken.None));

        // Assert
        Assert.Contains("No response of type Message is queued", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Enqueue_WhenResponseIsNull_Throws()
    {
        // Arrange
        var client = new FakeTelegramBotClient();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => client.Enqueue<User?>(null));

        // Assert
        Assert.Equal("response", exception.ParamName);
    }
}
