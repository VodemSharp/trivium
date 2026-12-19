using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Updates;

public sealed class UpdateEnvelopeTests
{
    [Fact]
    public void Create_ResolvesMessageEnvelope()
    {
        // Arrange
        var receivedAt = new DateTimeOffset(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        var update = UpdateBuilder.CreateMessage(chatId: 7, userId: 9, updateId: 3);

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.Webhook, receivedAt, "{}");

        // Assert
        var actor = Assert.IsType<UserActor>(envelope.Actor);

        Assert.Equal(new BotId(1), envelope.BotId);
        Assert.Equal(new UpdateId(3), envelope.UpdateId);
        Assert.Same(update, envelope.Update);
        Assert.Equal(UpdateKind.Message, envelope.Kind);
        Assert.Equal(9, actor.UserId.Value);
        Assert.Equal(7, envelope.Chat?.Id);
        Assert.Equal(receivedAt, envelope.ReceivedAt);
        Assert.Equal(UpdateSource.Webhook, envelope.Source);
        Assert.Equal("{}", envelope.RawJson);
    }

    [Fact]
    public void Create_LeavesUnknownUpdateWithoutActorOrChat()
    {
        // Arrange
        var update = new Update
        {
            Id = 1
        };

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        Assert.Equal(UpdateKind.Unknown, envelope.Kind);
        Assert.Null(envelope.Actor);
        Assert.Null(envelope.Chat);
    }

    [Fact]
    public void Create_RecordsThePollingSource()
    {
        // Arrange
        var update = UpdateBuilder.CreateMessage();

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.Polling, default);

        // Assert
        Assert.Equal(UpdateSource.Polling, envelope.Source);
    }

    [Fact]
    public void Create_RejectsNullUpdate()
    {
        // Assert
        Assert.Throws<ArgumentNullException>(
            () => UpdateEnvelope.Create(new BotId(1), null!, UpdateSource.InProcess, default));
    }

    [Fact]
    public void Create_RejectsInvalidUpdateId()
    {
        // Arrange
        var update = new Update
        {
            Id = 0,
            Message = new Message
            {
                Id = 1,
                Chat = new Chat
                {
                    Id = 1,
                    Type = ChatType.Private,
                    FirstName = "Tester"
                },
                From = new User
                {
                    Id = 1,
                    FirstName = "Tester"
                }
            }
        };

        // Assert
        Assert.Throws<MalformedUpdateException>(
            () => UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default));
    }

    [Fact]
    public void Create_RejectsInvalidActorId()
    {
        // Arrange
        var update = new Update
        {
            Id = 1,
            Message = new Message
            {
                Id = 1,
                Chat = new Chat
                {
                    Id = 1,
                    Type = ChatType.Private,
                    FirstName = "Tester"
                },
                From = new User
                {
                    Id = 0,
                    FirstName = "Broken"
                }
            }
        };

        // Assert
        Assert.Throws<MalformedUpdateException>(
            () => UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default));
    }
}
