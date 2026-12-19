extern alias MultiBotSample;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using MultiBotApplication = MultiBotSample::Trivium.Generated.TriviumApplication;

namespace Trivium.Sample.Tests.Scenarios.MultiBot;

public sealed class MultiBotSampleTests
{
    private const long SupportBotId = 100;
    private const long ShopBotId = 200;

    [Fact]
    public async Task Dispatch_Start_RepliesFromTheBotThatReceivedTheUpdate()
    {
        // Arrange
        var support = new FakeTelegramBotClient(SupportBotId);
        support.Enqueue(CreateReply());

        var shop = new FakeTelegramBotClient(ShopBotId);
        shop.Enqueue(CreateReply());

        await using var provider = CreateProvider(support, shop);
        var supportDispatcher = CreateDispatcher(provider, "support");
        var shopDispatcher = CreateDispatcher(provider, "shop");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var supportResult = await supportDispatcher.DispatchAsync(
            new BotId(SupportBotId),
            UpdateBuilder.CreateMessage(chatId: 42, userId: 1),
            ct);

        var shopResult = await shopDispatcher.DispatchAsync(
            new BotId(ShopBotId),
            UpdateBuilder.CreateMessage(chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, supportResult);
        Assert.Equal(DispatchResult.Dispatched, shopResult);

        var supportRequest = Assert.IsType<SendMessageRequest>(Assert.Single(support.Requests));
        var shopRequest = Assert.IsType<SendMessageRequest>(Assert.Single(shop.Requests));

        Assert.Equal("Support bot ready. Use /ticket <message> or /help.", supportRequest.Text);
        Assert.Equal("Shop bot ready. Browse /catalog or /help.", shopRequest.Text);
    }

    [Fact]
    public async Task Dispatch_BotSpecificRoutes_AreIgnoredByTheOtherBot()
    {
        // Arrange
        var support = new FakeTelegramBotClient(SupportBotId);
        var shop = new FakeTelegramBotClient(ShopBotId);
        await using var provider = CreateProvider(support, shop);
        var supportDispatcher = CreateDispatcher(provider, "support");
        var shopDispatcher = CreateDispatcher(provider, "shop");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var shopResult = await shopDispatcher.DispatchAsync(
            new BotId(ShopBotId),
            UpdateBuilder.CreateMessage("/ticket printer is offline", chatId: 42, userId: 1),
            ct);

        var supportResult = await supportDispatcher.DispatchAsync(
            new BotId(SupportBotId),
            UpdateBuilder.CreateMessage("/catalog", chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, shopResult);
        Assert.Equal(DispatchResult.Dispatched, supportResult);
        Assert.Empty(support.Requests);
        Assert.Empty(shop.Requests);
    }

    [Fact]
    public async Task Dispatch_Ticket_UsesTheRemainingArguments()
    {
        // Arrange
        var support = new FakeTelegramBotClient(SupportBotId);
        support.Enqueue(CreateReply());

        var shop = new FakeTelegramBotClient(ShopBotId);
        await using var provider = CreateProvider(support, shop);
        var dispatcher = CreateDispatcher(provider, "support");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(SupportBotId),
            UpdateBuilder.CreateMessage("/ticket printer is offline", chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(support.Requests));

        Assert.Equal("Support ticket opened: printer is offline", request.Text);
    }

    [Fact]
    public async Task Dispatch_Ticket_WithoutAText_RepliesWithUsage()
    {
        // Arrange
        var support = new FakeTelegramBotClient(SupportBotId);
        support.Enqueue(CreateReply());

        var shop = new FakeTelegramBotClient(ShopBotId);
        await using var provider = CreateProvider(support, shop);
        var dispatcher = CreateDispatcher(provider, "support");
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(SupportBotId),
            UpdateBuilder.CreateMessage("/ticket", chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(support.Requests));

        Assert.Equal("Usage: /ticket <message>", request.Text);
    }

    [Fact]
    public async Task Dispatch_SharedHelp_ReportsTheCurrentBotIdentity()
    {
        // Arrange
        var support = new FakeTelegramBotClient(SupportBotId);
        support.Enqueue(CreateReply());

        var shop = new FakeTelegramBotClient(ShopBotId);
        shop.Enqueue(CreateReply());

        await using var provider = CreateProvider(support, shop);
        var supportDispatcher = CreateDispatcher(provider, "support");
        var shopDispatcher = CreateDispatcher(provider, "shop");
        var ct = TestContext.Current.CancellationToken;

        // Act
        await supportDispatcher.DispatchAsync(
            new BotId(SupportBotId),
            UpdateBuilder.CreateMessage("/help", chatId: 42, userId: 1),
            ct);

        await shopDispatcher.DispatchAsync(
            new BotId(ShopBotId),
            UpdateBuilder.CreateMessage("/help", chatId: 42, userId: 1),
            ct);

        // Assert
        var supportRequest = Assert.IsType<SendMessageRequest>(Assert.Single(support.Requests));
        var shopRequest = Assert.IsType<SendMessageRequest>(Assert.Single(shop.Requests));

        Assert.Equal(
            "Support bot (@support_sample_bot): /start, /ticket <message>, /help.",
            supportRequest.Text);

        Assert.Equal(
            "Shop bot (@shop_sample_bot): /start, /catalog, /help.",
            shopRequest.Text);
    }

    [Fact]
    public void GeneratedManifest_ScopesCommandsPerBot()
    {
        // Act
        var supportCommands = MultiBotApplication.GetCommands("support");
        var shopCommands = MultiBotApplication.GetCommands("shop");

        // Assert
        Assert.Equal(["start", "ticket", "help"], supportCommands.Select(static command => command.Command));
        Assert.Equal(["start", "catalog", "help"], shopCommands.Select(static command => command.Command));
        Assert.Equal(
            ["Start the support bot.", "Open a support ticket: /ticket <message>.", "Show the commands for this bot."],
            supportCommands.Select(static command => command.Description));

        Assert.Equal(
            ["Start the shop bot.", "List the sample catalog.", "Show the commands for this bot."],
            shopCommands.Select(static command => command.Description));

        Assert.Equal([UpdateType.Message], MultiBotApplication.GetAllowedUpdates("support"));
        Assert.Equal([UpdateType.Message], MultiBotApplication.GetAllowedUpdates("shop"));
    }

    private static ServiceProvider CreateProvider(FakeTelegramBotClient support, FakeTelegramBotClient shop)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTrivium<MultiBotApplication>((trivium, _) =>
        {
            trivium.AddBot("support", bot => bot
                .UsePolling()
                .WithToken("100:local-token")
                .WithUsername("support_sample_bot")
                .WithCommandSync(CommandSyncMode.MissingOnly));

            trivium.AddBot("shop", bot => bot
                .UsePolling()
                .WithToken("200:local-token")
                .WithUsername("shop_sample_bot")
                .WithCommandSync(CommandSyncMode.MissingOnly));
        });

        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("support", support));
        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("shop", shop));

        return services.BuildServiceProvider();
    }

    private static IUpdateDispatcher CreateDispatcher(ServiceProvider provider, string botName)
    {
        return provider.GetRequiredKeyedService<IUpdateDispatcher>(botName);
    }

    private static Message CreateReply()
    {
        return new Message
        {
            Id = 20,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 42,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        };
    }
}
