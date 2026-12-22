extern alias BusinessSample;
using System.Net;
using System.Reflection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using BusinessSampleState = BusinessSample::Trivium.Sample.Business.Services.BusinessConnectionState;

namespace Trivium.Sample.Tests.Scenarios.Business;

public sealed class BusinessSampleTests
{
    private const long BotId = 100;

    [Fact]
    public async Task Post_BusinessMessageCatalog_RepliesWithTheCatalog()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/catalog", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<SendMessageRequest>(
            Assert.Single(bot.Requests.OfType<SendMessageRequest>()));

        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal("Business catalog: live photos, gifts and Stories.", request.Text);
    }

    [Fact]
    public async Task Post_EditedBusinessMessageCatalog_EditsTheMessage()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateMessage(chatId: 42, messageId: 11));

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateEditedBusinessMessage("/catalog", chatId: 42, userId: 42, messageId: 11),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<EditMessageTextRequest>(
            Assert.Single(bot.Requests.OfType<EditMessageTextRequest>()));

        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal(11, request.MessageId);
        Assert.Equal("Business catalog refreshed.", request.Text);
    }

    [Fact]
    public async Task Post_BusinessMessageRead_MarksTheMessageAsRead()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/read", chatId: 42, userId: 42, messageId: 11),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<ReadBusinessMessageRequest>(
            Assert.Single(bot.Requests.OfType<ReadBusinessMessageRequest>()));

        Assert.Equal("business", request.BusinessConnectionId);
        Assert.Equal(42, request.ChatId);
        Assert.Equal(11, request.MessageId);
    }

    [Fact]
    public async Task Post_BusinessMessageDelete_DeletesTheMessage()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/delete", chatId: 42, userId: 42, messageId: 11),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<DeleteBusinessMessagesRequest>(
            Assert.Single(bot.Requests.OfType<DeleteBusinessMessagesRequest>()));

        Assert.Equal("business", request.BusinessConnectionId);
        Assert.Equal([11], request.MessageIds);
    }

    [Fact]
    public async Task Post_BusinessConnection_RecordsTheConnectionState()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessConnection(userId: 42, isEnabled: true),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var state = factory.Services.GetRequiredService<BusinessSampleState>();
        Assert.True(state.IsEnabled);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_DeletedBusinessMessages_RecordsTheDeletedIds()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateDeletedBusinessMessages(chatId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var state = factory.Services.GetRequiredService<BusinessSampleState>();
        Assert.Equal([1, 2], state.LastDeletedMessageIds);
    }

    [Fact]
    public async Task Post_BusinessMessageProfile_RenamesTheBusinessAccount()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/profile", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<SetBusinessAccountNameRequest>(
            Assert.Single(bot.Requests.OfType<SetBusinessAccountNameRequest>()));

        Assert.Equal("business", request.BusinessConnectionId);
        Assert.Equal("Trivium Business", request.FirstName);
    }

    [Fact]
    public async Task Post_BusinessMessageStory_PostsABusinessStory()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(new Story
        {
            Id = 7,
            Chat = CreateChat(42)
        });

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/story", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<PostStoryRequest>(Assert.Single(bot.Requests.OfType<PostStoryRequest>()));
        Assert.Equal("business", request.BusinessConnectionId);
        Assert.Equal(86400, request.ActivePeriod);
        Assert.Equal("Trivium business Story", request.Caption);
    }

    [Fact]
    public async Task Post_BusinessMessageChecklist_SendsAChecklist()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/checklist", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<SendChecklistRequest>(
            Assert.Single(bot.Requests.OfType<SendChecklistRequest>()));

        Assert.Equal("business", request.BusinessConnectionId);
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal("Business checklist", request.Checklist.Title);
        Assert.Equal(2, request.Checklist.Tasks.Count());
    }

    [Fact]
    public async Task Post_BusinessMessageBalance_RepliesWithTheStarsBalance()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(new StarAmount
        {
            Amount = 25
        });

        bot.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/balance", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var balanceRequest = Assert.IsType<GetBusinessAccountStarBalanceRequest>(
            Assert.Single(bot.Requests.OfType<GetBusinessAccountStarBalanceRequest>()));

        Assert.Equal("business", balanceRequest.BusinessConnectionId);

        var reply = Assert.IsType<SendMessageRequest>(
            Assert.Single(bot.Requests.OfType<SendMessageRequest>()));

        Assert.Equal("Business Stars balance: 25.", reply.Text);
    }

    [Fact]
    public async Task Post_BusinessMessageGifts_RepliesWithTheGiftCount()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(new OwnedGifts
        {
            TotalCount = 2,
            Gifts = []
        });

        bot.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateBusinessMessage("/gifts", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var giftsRequest = Assert.IsType<GetBusinessAccountGiftsRequest>(
            Assert.Single(bot.Requests.OfType<GetBusinessAccountGiftsRequest>()));

        Assert.Equal("business", giftsRequest.BusinessConnectionId);

        var reply = Assert.IsType<SendMessageRequest>(
            Assert.Single(bot.Requests.OfType<SendMessageRequest>()));

        Assert.Equal("Business account owns 2 gifts.", reply.Text);
    }

    [Fact]
    public async Task Post_PreCheckoutQuery_AnswersTheQuery()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreatePreCheckoutQuery(userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<AnswerPreCheckoutQueryRequest>(
            Assert.Single(bot.Requests.OfType<AnswerPreCheckoutQueryRequest>()));

        Assert.Equal("checkout", request.PreCheckoutQueryId);
        Assert.True(request.Ok);
    }

    [Fact]
    public async Task Post_RefundCommand_RefundsTheUsersStarsPayment()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateMessage("/refund", userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<RefundStarPaymentRequest>(
            Assert.Single(bot.Requests.OfType<RefundStarPaymentRequest>()));

        Assert.Equal(42, request.UserId);
        Assert.Equal("sample-charge-id", request.TelegramPaymentChargeId);
    }

    [Fact]
    public async Task Post_GiftCommand_SendsAGift()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateMessage("/gift", chatId: 42, userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<SendGiftRequest>(Assert.Single(bot.Requests.OfType<SendGiftRequest>()));

        Assert.Null(request.ChatId);
        Assert.Equal(42, request.UserId);
        Assert.Equal("sample-gift", request.GiftId);
        Assert.Equal("A gift from Trivium", request.Text);
    }

    [Fact]
    public async Task Post_GuestMessage_AnswersTheGuestQuery()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(new SentGuestMessage
        {
            InlineMessageId = "guest-inline"
        });

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateGuestMessage("/guest", userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<AnswerGuestQueryRequest>(
            Assert.Single(bot.Requests.OfType<AnswerGuestQueryRequest>()));

        Assert.Equal("guest-query", request.GuestQueryId);
    }

    [Fact]
    public async Task Post_ChatJoinRequest_AnswersTheJoinRequestQuery()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(true);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateChatJoinRequest(userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var request = Assert.IsType<AnswerChatJoinRequestQueryRequest>(
            Assert.Single(bot.Requests.OfType<AnswerChatJoinRequestQueryRequest>()));

        Assert.Equal("query", request.ChatJoinRequestQueryId);
        Assert.Equal("approve", request.Result);
    }

    [Fact]
    public async Task Post_MessageReaction_RecordsTheReactionCount()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreateMessageReaction(userId: 42),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var state = factory.Services.GetRequiredService<BusinessSampleState>();
        Assert.Equal(1, state.LastReactionCount);
    }

    [Fact]
    public async Task Post_PurchasedPaidMedia_RecordsThePayload()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await PostAsync(
            client,
            UpdateBuilder.CreatePurchasedPaidMedia(userId: 42, payload: "paid-media"),
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var state = factory.Services.GetRequiredService<BusinessSampleState>();
        Assert.Equal("paid-media", state.LastPaidMediaPayload);
    }

    [Fact]
    public void GeneratedApplication_AdvertisesOnlyRoutedUpdateKinds()
    {
        // Arrange
        var assembly = typeof(BusinessSample::Program).Assembly;
        var application = assembly.GetType("Trivium.Generated.TriviumApplication", throwOnError: true);
        Assert.NotNull(application);
        var method = application.GetMethod("GetAllowedUpdates", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(method);

        UpdateType[] expected =
        [
            UpdateType.Message,
            UpdateType.PreCheckoutQuery,
            UpdateType.ChatJoinRequest,
            UpdateType.BusinessConnection,
            UpdateType.BusinessMessage,
            UpdateType.EditedBusinessMessage,
            UpdateType.DeletedBusinessMessages,
            UpdateType.MessageReaction,
            UpdateType.PurchasedPaidMedia,
            UpdateType.GuestMessage
        ];

        // Act
        var result = method.Invoke(null, ["main"]);

        // Assert
        var allowed = Assert.IsAssignableFrom<IReadOnlyList<UpdateType>>(result);
        Assert.Equal(expected, allowed);
    }

    private static WebApplicationFactory<BusinessSample::Program> CreateFactory(FakeTelegramBotClient bot)
    {
        return new WebApplicationFactory<BusinessSample::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.AddKeyedSingleton<ITelegramBotClient>("main", bot);
                });
            });
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, Update update, CancellationToken ct)
    {
        return WebhookTestSupport.PostUpdateAsync(
            client,
            WebhookTestSupport.PathFor(BotId),
            update,
            ct);
    }

    private static Message CreateMessage(long chatId, int messageId)
    {
        return new Message
        {
            Id = messageId,
            Chat = CreateChat(chatId)
        };
    }

    private static Chat CreateChat(long chatId)
    {
        return new Chat
        {
            Id = chatId,
            Type = ChatType.Private,
            FirstName = "Tester"
        };
    }
}
