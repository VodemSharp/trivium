using System.Reflection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Testing;

public sealed class UpdateBuilderTests
{
    private static readonly UpdateFixture[] _fixtures = BuildFixtures();

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Create_ProducesTheDeclaredKindWithItsPayload(string scenario)
    {
        // Arrange
        var fixture = _fixtures.Single(item => item.Name == scenario);
        var update = fixture.Create();
        var expectedType = Enum.Parse<UpdateType>(fixture.Kind.ToString());

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, DateTimeOffset.UnixEpoch);

        // Assert
        Assert.Equal(expectedType, update.Type);
        Assert.Equal(fixture.Kind, envelope.Kind);

        if (fixture.Kind is UpdateKind.Unknown)
        {
            Assert.False(fixture.Kind.TryGetPayloadType(out _));
            Assert.Null(GetPayload(update, fixture.Kind));

            return;
        }

        Assert.True(fixture.Kind.TryGetPayloadType(out var payloadType));
        Assert.NotNull(payloadType);

        var payload = GetPayload(update, fixture.Kind);

        Assert.NotNull(payload);
        Assert.Equal(payloadType, payload.GetType());
    }

    [Fact]
    public void Fixtures_CoverEveryUpdateKindOnce()
    {
        // Arrange
        var expected = Enum.GetValues<UpdateKind>()
            .Order()
            .ToArray();

        // Act
        var actual = _fixtures
            .Select(static fixture => fixture.Kind)
            .Order()
            .ToArray();

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Fixtures_AreNamedForTheirKind()
    {
        // Assert
        Assert.All(_fixtures, static fixture => Assert.Equal(fixture.Kind.ToString(), fixture.Name));
    }

    [Fact]
    public void CreatePoll_IncludesOptionsDescriptionAndRevoting()
    {
        // Act
        var update = UpdateBuilder.CreatePoll(
            question: "Tea or coffee?",
            allowsMultipleAnswers: true,
            updateId: 9);

        // Assert
        var poll = Assert.IsType<Poll>(update.Poll);

        Assert.Equal(9, update.Id);
        Assert.Equal("Tea or coffee?", poll.Question);
        Assert.Equal(["Yes", "No"], poll.Options.Select(static option => option.Text));
        Assert.Equal(["yes", "no"], poll.Options.Select(static option => option.PersistentId));
        Assert.NotNull(poll.Description);
        Assert.True(poll.AllowsRevoting);
        Assert.True(poll.AllowsMultipleAnswers);
    }

    [Fact]
    public void CreateBusinessMessage_SetsTheBusinessConnection()
    {
        // Act
        var update = UpdateBuilder.CreateBusinessMessage("/order", chatId: 7, userId: 9, updateId: 3, messageId: 11);

        // Assert
        var message = Assert.IsType<Message>(update.BusinessMessage);

        Assert.Equal(3, update.Id);
        Assert.Equal(11, message.Id);
        Assert.Equal(7, message.Chat.Id);
        Assert.Equal(9, message.From?.Id);
        Assert.Equal("business", message.BusinessConnectionId);
        Assert.Equal("/order", message.Text);
    }

    [Fact]
    public void CreateEditedBusinessMessage_SetsTheBusinessConnection()
    {
        // Act
        var update = UpdateBuilder.CreateEditedBusinessMessage("/edited");

        // Assert
        var message = Assert.IsType<Message>(update.EditedBusinessMessage);

        Assert.Equal("business", message.BusinessConnectionId);
        Assert.Equal("/edited", message.Text);
    }

    [Fact]
    public void CreateDeletedBusinessMessages_SetsMultipleMessageIds()
    {
        // Act
        var update = UpdateBuilder.CreateDeletedBusinessMessages(chatId: 7, updateId: 3);

        // Assert
        var deleted = Assert.IsType<BusinessMessagesDeleted>(update.DeletedBusinessMessages);

        Assert.Equal(3, update.Id);
        Assert.Equal("business", deleted.BusinessConnectionId);
        Assert.Equal(7, deleted.Chat.Id);
        Assert.Equal([1, 2], deleted.MessageIds);
    }

    [Fact]
    public void CreateMessageReaction_IncludesOldAndNewReactions()
    {
        // Act
        var update = UpdateBuilder.CreateMessageReaction(chatId: -1002, messageId: 5, userId: 9, updateId: 4);

        // Assert
        var reaction = Assert.IsType<MessageReactionUpdated>(update.MessageReaction);
        var oldReaction = Assert.IsType<ReactionTypeEmoji>(Assert.Single(reaction.OldReaction));
        var newReaction = Assert.IsType<ReactionTypeEmoji>(Assert.Single(reaction.NewReaction));

        Assert.Equal(-1002, reaction.Chat.Id);
        Assert.Equal(5, reaction.MessageId);
        Assert.Equal(9, reaction.User?.Id);
        Assert.Equal("👀", oldReaction.Emoji);
        Assert.Equal("👍", newReaction.Emoji);
    }

    [Fact]
    public void CreateMessageReactionCount_IncludesTheReactionCount()
    {
        // Act
        var update = UpdateBuilder.CreateMessageReactionCount();

        // Assert
        var counts = Assert.IsType<MessageReactionCountUpdated>(update.MessageReactionCount);
        var count = Assert.Single(counts.Reactions);
        var reaction = Assert.IsType<ReactionTypeEmoji>(count.Type);

        Assert.Equal("👍", reaction.Emoji);
        Assert.Equal(3, count.TotalCount);
    }

    [Fact]
    public void CreateChatBoost_UsesTheBoostingUser()
    {
        // Act
        var update = UpdateBuilder.CreateChatBoost(chatId: -1002, userId: 9);

        // Assert
        var boost = Assert.IsType<ChatBoostUpdated>(update.ChatBoost);
        var source = Assert.IsType<ChatBoostSourcePremium>(boost.Boost.Source);

        Assert.Equal(-1002, boost.Chat.Id);
        Assert.Equal("boost", boost.Boost.BoostId);
        Assert.Equal(9, source.User.Id);
        Assert.True(boost.Boost.ExpirationDate > boost.Boost.AddDate);
    }

    [Fact]
    public void CreateRemovedChatBoost_UsesTheBoostingUser()
    {
        // Act
        var update = UpdateBuilder.CreateRemovedChatBoost(chatId: -1002, userId: 9);

        // Assert
        var removed = Assert.IsType<ChatBoostRemoved>(update.RemovedChatBoost);
        var source = Assert.IsType<ChatBoostSourcePremium>(removed.Source);

        Assert.Equal(-1002, removed.Chat.Id);
        Assert.Equal("boost", removed.BoostId);
        Assert.Equal(9, source.User.Id);
    }

    [Fact]
    public void CreateManagedBot_MarksTheManagedBotAsABot()
    {
        // Act
        var update = UpdateBuilder.CreateManagedBot(userId: 9, botUserId: 42);

        // Assert
        var managed = Assert.IsType<ManagedBotUpdated>(update.ManagedBot);

        Assert.Equal(9, managed.User.Id);
        Assert.False(managed.User.IsBot);
        Assert.Equal(42, managed.Bot.Id);
        Assert.True(managed.Bot.IsBot);
    }

    [Fact]
    public void CreateGuestMessage_UsesTheGuestCallerAsActor()
    {
        // Arrange
        var update = UpdateBuilder.CreateGuestMessage(chatId: -1002, userId: 9, guestUserId: 42);

        // Act
        var envelope = UpdateEnvelope.Create(new BotId(1), update, UpdateSource.InProcess, default);

        // Assert
        var message = Assert.IsType<Message>(update.GuestMessage);
        var actor = Assert.IsType<UserActor>(envelope.Actor);

        Assert.Equal("guest-query", message.GuestQueryId);
        Assert.Equal(9, message.From?.Id);
        Assert.True(message.GuestBotCallerUser?.IsBot);
        Assert.Equal(42, actor.UserId.Value);
    }

    [Fact]
    public void CreateStoppedMessageGeneration_IncludesTheThreadAndDraft()
    {
        // Act
        var update = UpdateBuilder.CreateStoppedMessageGeneration(chatId: -1002, draftId: 12);

        // Assert
        var stopped = Assert.IsType<MessageGenerationStopped>(update.StoppedMessageGeneration);

        Assert.Equal(-1002, stopped.Chat.Id);
        Assert.Equal(7, stopped.MessageThreadId);
        Assert.Equal(12, stopped.DraftId);
    }

    [Fact]
    public void CreateBusinessConnection_DefaultsToEnabled()
    {
        // Act
        var update = UpdateBuilder.CreateBusinessConnection(userId: 9);

        // Assert
        var connection = Assert.IsType<BusinessConnection>(update.BusinessConnection);

        Assert.Equal("business", connection.Id);
        Assert.Equal(9, connection.User.Id);
        Assert.Equal(9, connection.UserChatId);
        Assert.True(connection.IsEnabled);
    }

    public static TheoryData<string> Fixtures()
    {
        var data = new TheoryData<string>();

        foreach (var fixture in _fixtures)
        {
            data.Add(fixture.Name);
        }

        return data;
    }

    private static UpdateFixture[] BuildFixtures()
    {
        return
        [
            new UpdateFixture("Message", UpdateKind.Message, static () => UpdateBuilder.CreateMessage()),
            new UpdateFixture(
                "EditedMessage",
                UpdateKind.EditedMessage,
                static () => UpdateBuilder.CreateEditedMessage()),
            new UpdateFixture("ChannelPost", UpdateKind.ChannelPost, static () => UpdateBuilder.CreateChannelPost()),
            new UpdateFixture("EditedChannelPost",
                UpdateKind.EditedChannelPost,
                static () => UpdateBuilder.CreateEditedChannelPost()),
            new UpdateFixture(
                "CallbackQuery",
                UpdateKind.CallbackQuery,
                static () => UpdateBuilder.CreateCallbackQuery()),
            new UpdateFixture("InlineQuery", UpdateKind.InlineQuery, static () => UpdateBuilder.CreateInlineQuery()),
            new UpdateFixture("ChosenInlineResult",
                UpdateKind.ChosenInlineResult,
                static () => UpdateBuilder.CreateChosenInlineResult()),
            new UpdateFixture(
                "ShippingQuery",
                UpdateKind.ShippingQuery,
                static () => UpdateBuilder.CreateShippingQuery()),
            new UpdateFixture(
                "PreCheckoutQuery",
                UpdateKind.PreCheckoutQuery,
                static () => UpdateBuilder.CreatePreCheckoutQuery()),
            new UpdateFixture("Poll", UpdateKind.Poll, static () => UpdateBuilder.CreatePoll()),
            new UpdateFixture("PollAnswer", UpdateKind.PollAnswer, static () => UpdateBuilder.CreatePollAnswer()),
            new UpdateFixture("ChatMember", UpdateKind.ChatMember, static () => UpdateBuilder.CreateChatMember()),
            new UpdateFixture("MyChatMember", UpdateKind.MyChatMember, static () => UpdateBuilder.CreateMyChatMember()),
            new UpdateFixture(
                "ChatJoinRequest",
                UpdateKind.ChatJoinRequest,
                static () => UpdateBuilder.CreateChatJoinRequest()),
            new UpdateFixture("BusinessConnection",
                UpdateKind.BusinessConnection,
                static () => UpdateBuilder.CreateBusinessConnection()),
            new UpdateFixture(
                "BusinessMessage",
                UpdateKind.BusinessMessage,
                static () => UpdateBuilder.CreateBusinessMessage()),
            new UpdateFixture("EditedBusinessMessage",
                UpdateKind.EditedBusinessMessage,
                static () => UpdateBuilder.CreateEditedBusinessMessage()),
            new UpdateFixture("DeletedBusinessMessages",
                UpdateKind.DeletedBusinessMessages,
                static () => UpdateBuilder.CreateDeletedBusinessMessages()),
            new UpdateFixture(
                "MessageReaction",
                UpdateKind.MessageReaction,
                static () => UpdateBuilder.CreateMessageReaction()),
            new UpdateFixture("MessageReactionCount",
                UpdateKind.MessageReactionCount,
                static () => UpdateBuilder.CreateMessageReactionCount()),
            new UpdateFixture("ChatBoost", UpdateKind.ChatBoost, static () => UpdateBuilder.CreateChatBoost()),
            new UpdateFixture("RemovedChatBoost",
                UpdateKind.RemovedChatBoost,
                static () => UpdateBuilder.CreateRemovedChatBoost()),
            new UpdateFixture("PurchasedPaidMedia",
                UpdateKind.PurchasedPaidMedia,
                static () => UpdateBuilder.CreatePurchasedPaidMedia()),
            new UpdateFixture("GuestMessage", UpdateKind.GuestMessage, static () => UpdateBuilder.CreateGuestMessage()),
            new UpdateFixture("ManagedBot", UpdateKind.ManagedBot, static () => UpdateBuilder.CreateManagedBot()),
            new UpdateFixture("Subscription", UpdateKind.Subscription, static () => UpdateBuilder.CreateSubscription()),
            new UpdateFixture("StoppedMessageGeneration",
                UpdateKind.StoppedMessageGeneration,
                static () => UpdateBuilder.CreateStoppedMessageGeneration()),
            new UpdateFixture("WidgetQuery", UpdateKind.WidgetQuery, static () => UpdateBuilder.CreateWidgetQuery()),
            new UpdateFixture("SharedWidgetQuery",
                UpdateKind.SharedWidgetQuery,
                static () => UpdateBuilder.CreateSharedWidgetQuery()),
            new UpdateFixture("Unknown", UpdateKind.Unknown, static () => UpdateBuilder.CreateUnknown())
        ];
    }

    private static object? GetPayload(Update update, UpdateKind kind)
    {
        if (kind is UpdateKind.Unknown)
        {
            return null;
        }

        var property = typeof(Update).GetProperty(kind.ToString(), BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(property);

        return property.GetValue(update);
    }

    private sealed record UpdateFixture(string Name, UpdateKind Kind, Func<Update> Create);
}
