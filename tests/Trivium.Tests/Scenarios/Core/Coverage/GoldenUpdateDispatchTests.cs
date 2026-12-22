using System.Text.Json;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.InlineQueryResults;
using Trivium.Dispatch;
using Trivium.Routing;
using Trivium.Testing.Harness;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Coverage;

public sealed class GoldenUpdateDispatchTests
{
    [Fact]
    public async Task MessageCommand_GoldenJson_DispatchesAndCapturesTheReply()
    {
        // Arrange
        var update = LoadUpdate("message_command");
        var route = new MessageRoute(UpdateKind.Message, "/ping");
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.ReplyAsync("pong", ct)))
            .Build();

        host.Client.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(host.Client.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal("pong", request.Text);
        Assert.NotNull(request.ReplyParameters);
        Assert.Equal(10, request.ReplyParameters.MessageId);
    }

    [Fact]
    public async Task CallbackQuery_GoldenJson_DispatchesAndCapturesTheAnswer()
    {
        // Arrange
        var update = LoadUpdate("callback_query");
        var route = new CallbackQueryRoute("menu:{section}");
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) =>
            {
                ctx.Parameters.TryGet("section", out var section);

                return new ValueTask(ctx.AnswerCallbackAsync($"section:{section}", ct));
            })
            .Build();

        host.Client.Enqueue(true);

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<AnswerCallbackQueryRequest>(Assert.Single(host.Client.Requests));
        Assert.Equal("callback", request.CallbackQueryId);
        Assert.Equal("section:settings", request.Text);
    }

    [Fact]
    public async Task BusinessMessage_GoldenJson_DispatchesAndCapturesTheReply()
    {
        // Arrange
        var update = LoadUpdate("business_message");
        var route = new MessageRoute(UpdateKind.BusinessMessage, "/catalog");
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.ReplyAsync("catalog", ct)))
            .Build();

        host.Client.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(host.Client.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal("catalog", request.Text);
    }

    [Fact]
    public async Task EditedBusinessMessage_GoldenJson_DispatchesAndCapturesTheReply()
    {
        // Arrange
        var update = LoadUpdate("edited_business_message");
        var route = new MessageRoute(UpdateKind.EditedBusinessMessage, "/catalog");
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.EditAsync("catalog", ct)))
            .Build();

        host.Client.Enqueue(CreateMessage(chatId: 42, messageId: 11));

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<EditMessageTextRequest>(Assert.Single(host.Client.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal(11, request.MessageId);
        Assert.Equal("catalog", request.Text);
    }

    [Fact]
    public async Task DeletedBusinessMessages_GoldenJson_DispatchesAndCapturesTheResponse()
    {
        // Arrange
        var update = LoadUpdate("deleted_business_messages");
        var route = new DefaultRoute(UpdateKind.DeletedBusinessMessages);
        var table = TriviumRouteTable.Create([route]);
        UpdateKind? observedKind = null;

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) =>
            {
                observedKind = ctx.Envelope.Kind;

                return new ValueTask(ctx.SendAsync("deleted", ct));
            })
            .Build();

        host.Client.Enqueue(CreateMessage(chatId: 42, messageId: 20));

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Equal(UpdateKind.DeletedBusinessMessages, observedKind);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(host.Client.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(42, chatId.Identifier);
        Assert.Equal("deleted", request.Text);
    }

    [Fact]
    public async Task MessageReaction_GoldenJson_DispatchesAndCapturesTheReaction()
    {
        // Arrange
        var update = LoadUpdate("message_reaction");
        var route = new DefaultRoute(UpdateKind.MessageReaction);
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) =>
            {
                var reaction = new ReactionTypeEmoji
                {
                    Emoji = "🎉"
                };

                return new ValueTask(ctx.SetReactionAsync([reaction], ct));
            })
            .Build();

        host.Client.Enqueue(true);

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SetMessageReactionRequest>(Assert.Single(host.Client.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(-1001, chatId.Identifier);
        Assert.Equal(13, request.MessageId);

        var actualReaction = Assert.Single(request.Reaction ?? []);
        var reactionType = Assert.IsType<ReactionTypeEmoji>(actualReaction);
        Assert.Equal("🎉", reactionType.Emoji);
    }

    [Fact]
    public async Task PreCheckoutQuery_GoldenJson_DispatchesAndCapturesTheAnswer()
    {
        // Arrange
        var update = LoadUpdate("pre_checkout_query");
        var route = new DefaultRoute(UpdateKind.PreCheckoutQuery);
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.AnswerPreCheckoutAsync(ct)))
            .Build();

        host.Client.Enqueue(true);

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<AnswerPreCheckoutQueryRequest>(Assert.Single(host.Client.Requests));
        Assert.Equal("checkout", request.PreCheckoutQueryId);
        Assert.True(request.Ok);
    }

    [Fact]
    public async Task PurchasedPaidMedia_GoldenJson_DispatchesAndCapturesTheAction()
    {
        // Arrange
        var update = LoadUpdate("purchased_paid_media");
        var route = new DefaultRoute(UpdateKind.PurchasedPaidMedia);
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.VerifyAsync("golden", ct)))
            .Build();

        host.Client.Enqueue(true);

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<VerifyUserRequest>(Assert.Single(host.Client.Requests));
        Assert.Equal(42, request.UserId);
        Assert.Equal("golden", request.CustomDescription);
    }

    [Fact]
    public async Task GuestMessage_GoldenJson_DispatchesAndCapturesTheAnswer()
    {
        // Arrange
        var update = LoadUpdate("guest_message");
        var route = new MessageRoute(UpdateKind.GuestMessage, "/guest");
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) =>
            {
                InlineQueryResult result = new InlineQueryResultArticle(
                    "result",
                    "Result",
                    new InputTextMessageContent("text"));

                return new ValueTask(ctx.AnswerGuestAsync(result, ct));
            })
            .Build();

        host.Client.Enqueue(new SentGuestMessage
        {
            InlineMessageId = "guest-inline"
        });

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<AnswerGuestQueryRequest>(Assert.Single(host.Client.Requests));
        Assert.Equal("guest-query", request.GuestQueryId);
    }

    [Fact]
    public async Task StoppedMessageGeneration_GoldenJson_DispatchesAndCapturesTheResponse()
    {
        // Arrange
        var update = LoadUpdate("stopped_message_generation");
        var route = new DefaultRoute(UpdateKind.StoppedMessageGeneration);
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.SendAsync("stopped", ct)))
            .Build();

        host.Client.Enqueue(CreateMessage(chatId: -1001, messageId: 20));

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(host.Client.Requests));
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(-1001, chatId.Identifier);
        Assert.Equal("stopped", request.Text);
    }

    [Fact]
    public async Task ChatJoinRequest_GoldenJson_DispatchesAndCapturesTheAnswer()
    {
        // Arrange
        var update = LoadUpdate("chat_join_request");
        var route = new DefaultRoute(UpdateKind.ChatJoinRequest);
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) =>
                new ValueTask(ctx.AnswerChatJoinRequestAsync(ChatJoinRequestQueryResult.Approve, ct)))
            .Build();

        host.Client.Enqueue(true);

        // Act
        var result = await host.DispatchAsync(update, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<AnswerChatJoinRequestQueryRequest>(Assert.Single(host.Client.Requests));
        Assert.Equal("query", request.ChatJoinRequestQueryId);
        Assert.Equal("approve", request.Result);
    }

    private static Update LoadUpdate(string name)
    {
        var path = Path.Combine(
            RepositoryRootResolver.Resolve(),
            "tests",
            "Trivium.Tests",
            "Fixtures",
            "Coverage",
            $"{name}.json");

        var json = File.ReadAllText(path);
        var update = JsonSerializer.Deserialize(json, JsonBotSerializerContext.Default.Update);

        Assert.NotNull(update);

        return update;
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
}
