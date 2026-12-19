extern alias PollingSample;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using PollingApplication = PollingSample::Trivium.Generated.TriviumApplication;
using PollingSampleOptions = PollingSample::Trivium.Sample.Polling.Options.SampleOptions;

namespace Trivium.Sample.Tests.Scenarios.Polling;

public sealed class PollingSampleTests
{
    private const long BotId = 100;

    [Fact]
    public async Task Dispatch_Repeat_UsesTheRouteParameterAndQuotedArguments()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply());
        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(BotId),
            UpdateBuilder.CreateMessage("/repeat 2 \"hello world\"", chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));

        Assert.Equal("hello world\nhello world", request.Text);
    }

    [Fact]
    public async Task Dispatch_Repeat_WithAnInvalidCount_RepliesWithUsage()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply());
        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(BotId),
            UpdateBuilder.CreateMessage("/repeat 0 hello", chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));

        Assert.Equal("Usage: /repeat <1-5> <message>", request.Text);
    }

    [Fact]
    public async Task Dispatch_Admin_WhenTheActorIsNotTheOwner_IsDeniedWithoutReplies()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        await using var provider = CreateProvider(ownerUserId: 1);
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(BotId),
            UpdateBuilder.CreateMessage("/admin", chatId: 42, userId: 2),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Dispatch_Admin_WhenTheActorIsTheOwner_Replies()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(CreateReply());
        await using var provider = CreateProvider(ownerUserId: 1);
        var dispatcher = CreateDispatcher(provider, bot);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(BotId),
            UpdateBuilder.CreateMessage("/admin", chatId: 42, userId: 1),
            ct);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var request = Assert.IsType<SendMessageRequest>(Assert.Single(bot.Requests));

        Assert.Equal("Admin group: only the configured owner sees this reply.", request.Text);
    }

    private static ServiceProvider CreateProvider(long ownerUserId = 1)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(
            Options.Create(
                new PollingSampleOptions
                {
                    Token = "100:local-token",
                    Username = "polling_sample_bot",
                    OwnerUserId = ownerUserId
                }));

        PollingApplication.RegisterServices(services);

        return services.BuildServiceProvider();
    }

    private static TriviumDispatcher CreateDispatcher(ServiceProvider provider, FakeTelegramBotClient bot)
    {
        var table = PollingApplication.CreateRouteTable();
        var invoker = PollingApplication.CreateHandlerInvoker();
        var bots = new Dictionary<BotId, ITelegramBotClient>
        {
            [new BotId(BotId)] = bot
        };

        return new TriviumDispatcher(
            table,
            bots,
            invoker,
            provider.GetRequiredService<IServiceScopeFactory>(),
            [],
            []);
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
