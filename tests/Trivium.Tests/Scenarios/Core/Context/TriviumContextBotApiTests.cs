using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;
using static Trivium.Tests.Utilities.ContextTestSupport;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Tests.Scenarios.Core.Context;

public sealed class TriviumContextBotApiTests
{
    [Fact]
    public async Task ReplyAsync_WithEphemeralParameters_SetsTheEphemeralDeliveryAndReply()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        var sent = CreateMessage(chatId: 7, messageId: 10);
        bot.Enqueue(sent);

        var ephemeral = new EphemeralMessageParameters
        {
            ReceiverUserId = 9,
            CallbackQueryId = "callback",
            ReplaceCallbackQueryMessage = true
        };

        // Act
        var actual = await context.ReplyAsync("hi", ephemeral, CancellationToken.None);

        // Assert
        Assert.Same(sent, actual);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Equal("hi", request.Text);
        Assert.NotNull(request.ReplyParameters);
        Assert.Equal(5, request.ReplyParameters.MessageId);
        Assert.Same(ephemeral, request.EphemeralMessageParameters);
    }

    [Fact]
    public async Task ReplyAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.ReplyAsync("hi", CancellationToken.None));

        // Assert
        Assert.Contains("no message", exception.Message);
    }

    [Fact]
    public async Task SetReactionAsync_SetsTheReactionOnTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        var reaction = CreateReaction("👍");

        // Act
        await context.SetReactionAsync([reaction], CancellationToken.None);

        // Assert
        var request = Assert.IsType<SetMessageReactionRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Equal(5, request.MessageId);
        Assert.Same(reaction, Assert.Single(request.Reaction ?? []));
        Assert.False(request.IsBig);
    }

    [Fact]
    public async Task SetReactionAsync_WithBigAnimation_SetsIsBig()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.SetReactionAsync([CreateReaction("🔥")], isBig: true, CancellationToken.None);

        // Assert
        var request = Assert.IsType<SetMessageReactionRequest>(Assert.Single(bot.Requests));
        Assert.True(request.IsBig);
    }

    [Theory]
    [InlineData("MessageReaction")]
    [InlineData("MessageReactionCount")]
    public async Task SetReactionAsync_OnAReactionUpdate_TargetsTheReactedMessage(string scenario)
    {
        // Arrange
        var update = scenario switch
        {
            "MessageReaction" => UpdateBuilder.CreateMessageReaction(chatId: -1002, messageId: 5),
            _ => UpdateBuilder.CreateMessageReactionCount(chatId: -1002, messageId: 5)
        };

        var context = CreateContext(update);
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.SetReactionAsync([CreateReaction("👍")], CancellationToken.None);

        // Assert
        var request = Assert.IsType<SetMessageReactionRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(-1002, chatId.Identifier);
        Assert.Equal(5, request.MessageId);
    }

    [Fact]
    public async Task SetReactionAsync_WhenReactionsAreNull_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => context.SetReactionAsync(null!, CancellationToken.None));

        // Assert
        Assert.Equal("reactions", exception.ParamName);
    }

    [Fact]
    public async Task SetReactionAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SetReactionAsync([CreateReaction("👍")], CancellationToken.None));

        // Assert
        Assert.Contains("no message", exception.Message);
        Assert.Empty(((FakeTelegramBotClient)context.BotClient).Requests);
    }

    [Fact]
    public async Task SetReactionAsync_WhenTelegramRejectsTheRequest_PropagatesTheApiException()
    {
        // Arrange
        var failure = new ApiRequestException("Forbidden: not enough rights", 403);
        var bot = new ThrowingBotClient(failure);
        var context = CreateContext(UpdateBuilder.CreateMessage(), bot: bot);

        // Act
        var actual = await Assert.ThrowsAsync<ApiRequestException>(
            () => context.SetReactionAsync([CreateReaction("👍")], CancellationToken.None));

        // Assert
        Assert.Same(failure, actual);
    }

    [Fact]
    public async Task DeleteReactionAsync_RemovesTheReactionFromTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.DeleteReactionAsync(userId: new UserId(9), actorChatId: null, CancellationToken.None);

        // Assert
        var request = Assert.IsType<DeleteMessageReactionRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Equal(5, request.MessageId);
        Assert.Equal(9, request.UserId);
        Assert.Null(request.ActorChatId);
    }

    [Fact]
    public async Task DeleteAllReactionsAsync_RemovesReactionsInTheUpdateChat()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.DeleteAllReactionsAsync(userId: null, actorChatId: new ChatId(-1001), CancellationToken.None);

        // Assert
        var request = Assert.IsType<DeleteAllMessageReactionsRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Null(request.UserId);
        Assert.Equal(-1001, request.ActorChatId);
    }

    [Fact]
    public async Task DeleteAllReactionsAsync_WhenTheUpdateHasNoChat_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.DeleteAllReactionsAsync(userId: null, actorChatId: null, CancellationToken.None));

        // Assert
        Assert.Contains("no chat", exception.Message);
    }

    [Fact]
    public async Task RefundStarPaymentAsync_RefundsTheUserActor()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePreCheckoutQuery(userId: 9));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.RefundStarPaymentAsync("charge-1", CancellationToken.None);

        // Assert
        var request = Assert.IsType<RefundStarPaymentRequest>(Assert.Single(bot.Requests));
        Assert.Equal(9, request.UserId);
        Assert.Equal("charge-1", request.TelegramPaymentChargeId);
    }

    [Fact]
    public async Task RefundStarPaymentAsync_WhenTheUpdateHasNoUserActor_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChannelPost());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.RefundStarPaymentAsync("charge-1", CancellationToken.None));

        // Assert
        Assert.Contains("no user actor", exception.Message);
    }

    [Fact]
    public async Task RefundStarPaymentAsync_WhenTheChargeIdIsEmpty_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePreCheckoutQuery());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => context.RefundStarPaymentAsync(" ", CancellationToken.None));

        // Assert
        Assert.StartsWith("telegramPaymentChargeId", exception.ParamName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task VerifyAsync_ForAUserActor_VerifiesTheUser()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(userId: 9));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.VerifyAsync("Verified organization", CancellationToken.None);

        // Assert
        var request = Assert.IsType<VerifyUserRequest>(Assert.Single(bot.Requests));
        Assert.Equal(9, request.UserId);
        Assert.Equal("Verified organization", request.CustomDescription);
    }

    [Fact]
    public async Task VerifyAsync_ForAChatActor_VerifiesTheChat()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChannelPost(channelId: -1002));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.VerifyAsync("Verified channel", CancellationToken.None);

        // Assert
        var request = Assert.IsType<VerifyChatRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(-1002, chatId.Identifier);
        Assert.Equal("Verified channel", request.CustomDescription);
    }

    [Fact]
    public async Task VerifyAsync_WithFormatting_ForAUserActor_ForwardsDescriptionOptions()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(userId: 9));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        var entities = new MessageEntity[]
        {
            new()
            {
                Type = MessageEntityType.TextLink,
                Offset = 0,
                Length = 8,
                Url = "https://example.com"
            }
        };

        // Act
        await context.VerifyAsync("Verified", ParseMode.Html, entities, CancellationToken.None);

        // Assert
        var request = Assert.IsType<VerifyUserRequest>(Assert.Single(bot.Requests));
        Assert.Equal(9, request.UserId);
        Assert.Equal("Verified", request.CustomDescription);
        Assert.Equal(ParseMode.Html, request.CustomDescriptionParseMode);
        Assert.Equal(entities, request.CustomDescriptionEntities);
    }

    [Fact]
    public async Task VerifyAsync_WithFormatting_ForAChatActor_ForwardsDescriptionOptions()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChannelPost(channelId: -1002));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        var entities = new MessageEntity[]
        {
            new()
            {
                Type = MessageEntityType.TextLink,
                Offset = 0,
                Length = 8,
                Url = "https://example.com"
            }
        };

        // Act
        await context.VerifyAsync("Verified", ParseMode.Html, entities, CancellationToken.None);

        // Assert
        var request = Assert.IsType<VerifyChatRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(-1002, chatId.Identifier);
        Assert.Equal("Verified", request.CustomDescription);
        Assert.Equal(ParseMode.Html, request.CustomDescriptionParseMode);
        Assert.Equal(entities, request.CustomDescriptionEntities);
    }

    [Fact]
    public async Task VerifyAsync_WhenTheUpdateHasNoActor_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateDeletedBusinessMessages());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.VerifyAsync("Verified", CancellationToken.None));

        // Assert
        Assert.Contains("no user or chat actor", exception.Message);
    }

    [Fact]
    public async Task RemoveVerificationAsync_ForAUserActor_RemovesTheVerification()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(userId: 9));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.RemoveVerificationAsync(CancellationToken.None);

        // Assert
        var request = Assert.IsType<RemoveUserVerificationRequest>(Assert.Single(bot.Requests));
        Assert.Equal(9, request.UserId);
    }

    [Fact]
    public async Task RemoveVerificationAsync_ForAChatActor_RemovesTheVerification()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChannelPost(channelId: -1002));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.RemoveVerificationAsync(CancellationToken.None);

        // Assert
        var request = Assert.IsType<RemoveChatVerificationRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(-1002, chatId.Identifier);
    }

    [Fact]
    public async Task RemoveVerificationAsync_WhenTheUpdateHasNoActor_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateDeletedBusinessMessages());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.RemoveVerificationAsync(CancellationToken.None));

        // Assert
        Assert.Contains("no user or chat actor", exception.Message);
    }

    [Fact]
    public async Task ApproveSuggestedPostAsync_ApprovesTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        var sendDate = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.FromHours(2));

        // Act
        await context.ApproveSuggestedPostAsync(sendDate, CancellationToken.None);

        // Assert
        var request = Assert.IsType<ApproveSuggestedPostRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId);
        Assert.Equal(5, request.MessageId);
        Assert.Equal(sendDate.UtcDateTime, request.SendDate);
    }

    [Fact]
    public async Task ApproveSuggestedPostAsync_WithoutASendDate_LeavesTheDateUnset()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.ApproveSuggestedPostAsync(sendDate: null, CancellationToken.None);

        // Assert
        var request = Assert.IsType<ApproveSuggestedPostRequest>(Assert.Single(bot.Requests));
        Assert.Null(request.SendDate);
    }

    [Fact]
    public async Task ApproveSuggestedPostAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePollAnswer());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.ApproveSuggestedPostAsync(sendDate: null, CancellationToken.None));

        // Assert
        Assert.Contains("no suggested post", exception.Message);
    }

    [Fact]
    public async Task DeclineSuggestedPostAsync_DeclinesTheUpdateMessage()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7, messageId: 5));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.DeclineSuggestedPostAsync("Not aligned with the channel", CancellationToken.None);

        // Assert
        var request = Assert.IsType<DeclineSuggestedPostRequest>(Assert.Single(bot.Requests));
        Assert.Equal(7, request.ChatId);
        Assert.Equal(5, request.MessageId);
        Assert.Equal("Not aligned with the channel", request.Comment);
    }

    [Fact]
    public async Task DeclineSuggestedPostAsync_WhenTheUpdateHasNoMessage_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreatePollAnswer());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.DeclineSuggestedPostAsync(comment: null, CancellationToken.None));

        // Assert
        Assert.Contains("no suggested post", exception.Message);
    }

    [Fact]
    public async Task SendLivePhotoAsync_SendsTheLivePhotoToTheUpdateChat()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7));
        var bot = (FakeTelegramBotClient)context.BotClient;
        var sent = CreateMessage(chatId: 7, messageId: 10);
        bot.Enqueue(sent);

        var livePhoto = new InputFileId("live-photo");
        var photo = new InputFileId("photo");

        // Act
        var actual = await context.SendLivePhotoAsync(livePhoto, photo, caption: "Live", CancellationToken.None);

        // Assert
        Assert.Same(sent, actual);

        var request = Assert.IsType<SendLivePhotoRequest>(Assert.Single(bot.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(7, chatId.Identifier);
        Assert.Same(livePhoto, request.LivePhoto);
        Assert.Same(photo, request.Photo);
        Assert.Equal("Live", request.Caption);
    }

    [Fact]
    public async Task SendLivePhotoAsync_WithoutACaption_SendsTheLivePhoto()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage(chatId: 7));
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(CreateMessage(chatId: 7, messageId: 10));

        // Act
        await context.SendLivePhotoAsync(
            new InputFileId("live-photo"),
            new InputFileId("photo"),
            CancellationToken.None);

        // Assert
        var request = Assert.IsType<SendLivePhotoRequest>(Assert.Single(bot.Requests));
        Assert.Null(request.Caption);
    }

    [Fact]
    public async Task SendLivePhotoAsync_WhenAnInputFileIsNull_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var livePhotoException = await Assert.ThrowsAsync<ArgumentNullException>(
            () => context.SendLivePhotoAsync(null!, new InputFileId("photo"), CancellationToken.None));

        var photoException = await Assert.ThrowsAsync<ArgumentNullException>(
            () => context.SendLivePhotoAsync(new InputFileId("live-photo"), null!, CancellationToken.None));

        // Assert
        Assert.Equal("livePhoto", livePhotoException.ParamName);
        Assert.Equal("photo", photoException.ParamName);
    }

    [Fact]
    public async Task SendLivePhotoAsync_WhenTheUpdateHasNoChat_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateInlineQuery());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SendLivePhotoAsync(
                new InputFileId("live-photo"),
                new InputFileId("photo"),
                CancellationToken.None));

        // Assert
        Assert.Contains("no chat", exception.Message);
    }

    [Fact]
    public async Task AnswerChatJoinRequestAsync_AnswersTheJoinRequestQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChatJoinRequest());
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.AnswerChatJoinRequestAsync(ChatJoinRequestQueryResult.Approve, CancellationToken.None);

        // Assert
        var request = Assert.IsType<AnswerChatJoinRequestQueryRequest>(Assert.Single(bot.Requests));
        Assert.Equal("query", request.ChatJoinRequestQueryId);
        Assert.Equal("approve", request.Result);
    }

    [Fact]
    public async Task AnswerChatJoinRequestAsync_WhenTheResultIsUndefined_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChatJoinRequest());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => context.AnswerChatJoinRequestAsync(
                (ChatJoinRequestQueryResult)int.MaxValue,
                CancellationToken.None));

        // Assert
        Assert.Equal("result", exception.ParamName);
    }

    [Fact]
    public async Task AnswerChatJoinRequestAsync_WhenTheUpdateHasNoJoinRequestQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.AnswerChatJoinRequestAsync(ChatJoinRequestQueryResult.Approve, CancellationToken.None));

        // Assert
        Assert.Contains("no chat join request query", exception.Message);
    }

    [Fact]
    public async Task SendChatJoinRequestWebAppAsync_SendsTheWebAppForTheJoinRequestQuery()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChatJoinRequest());
        var bot = (FakeTelegramBotClient)context.BotClient;
        bot.Enqueue(true);

        // Act
        await context.SendChatJoinRequestWebAppAsync("https://example.test/join", CancellationToken.None);

        // Assert
        var request = Assert.IsType<SendChatJoinRequestWebAppRequest>(Assert.Single(bot.Requests));
        Assert.Equal("query", request.ChatJoinRequestQueryId);
        Assert.Equal("https://example.test/join", request.WebAppUrl);
    }

    [Fact]
    public async Task SendChatJoinRequestWebAppAsync_WhenTheUrlIsEmpty_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateChatJoinRequest());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => context.SendChatJoinRequestWebAppAsync(" ", CancellationToken.None));

        // Assert
        Assert.StartsWith("webAppUrl", exception.ParamName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SendChatJoinRequestWebAppAsync_WhenTheUpdateHasNoJoinRequestQuery_Throws()
    {
        // Arrange
        var context = CreateContext(UpdateBuilder.CreateMessage());

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.SendChatJoinRequestWebAppAsync("https://example.test/join", CancellationToken.None));

        // Assert
        Assert.Contains("no chat join request query", exception.Message);
    }
}
