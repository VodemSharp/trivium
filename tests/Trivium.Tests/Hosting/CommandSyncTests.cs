using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting.Commands;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using ChatId = Telegram.Bot.Types.ChatId;

namespace Trivium.Tests.Hosting;

public sealed class CommandSyncTests
{
    [Fact]
    public async Task StartAsync_WhenModeIsNone_DoesNotCallTelegram()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.None);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Empty(client.GetRequests);
        Assert.Empty(client.SetRequests);
        Assert.Empty(client.DeleteRequests);
    }

    [Fact]
    public async Task StartAsync_WhenMissingOnlyAndTheScopeIsEmpty_AddsTheCatalog()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.MissingOnly);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);
        var scope = request.Scope;

        Assert.NotNull(scope);
        Assert.Equal(BotCommandScopeType.Default, scope.Type);
        Assert.Equal(["start"], request.Commands.Select(static command => command.Command));
    }

    [Fact]
    public async Task StartAsync_WhenMissingOnlyAndManualCommandsExist_KeepsThem()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Seed(null, new BotCommand("manual", "Manual command"));

        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.MissingOnly);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);

        Assert.Equal(["manual", "start"], request.Commands.Select(static command => command.Command));
    }

    [Fact]
    public async Task StartAsync_WhenMissingOnlyAndNothingIsMissing_DoesNotSetCommands()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Seed(
            null,
            new BotCommand("manual", "Manual command"),
            new BotCommand("start", "Start the bot"));

        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.MissingOnly);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Empty(client.SetRequests);
        Assert.Single(client.GetRequests);
    }

    [Fact]
    public async Task StartAsync_WhenReplaceAndManualCommandsExist_ReplacesThem()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Seed(null, new BotCommand("manual", "Manual command"));

        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);

        Assert.Equal(["start"], request.Commands.Select(static command => command.Command));
    }

    [Fact]
    public async Task StartAsync_WhenReplaceAndTheCommandsMatch_DoesNotSetCommands()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Seed(null, new BotCommand("start", "Start the bot"));

        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Empty(client.SetRequests);
        Assert.Single(client.GetRequests);
    }

    [Fact]
    public async Task StartAsync_WhenReplaceAndTheCatalogIsEmpty_DeletesCommands()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Seed(null, new BotCommand("manual", "Manual command"));

        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(provider, _ => [], bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Single(client.DeleteRequests);
        Assert.Empty(client.SetRequests);
    }

    [Fact]
    public async Task StartAsync_WhenMissingOnlyAndTheCatalogIsEmpty_DoesNotCallTelegram()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.MissingOnly);
        var service = CreateService(provider, _ => [], bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Empty(client.GetRequests);
        Assert.Empty(client.SetRequests);
        Assert.Empty(client.DeleteRequests);
    }

    [Fact]
    public async Task StartAsync_SynchronizesEveryScope()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));

        var scopes = new BotCommandScope[]
        {
            BotCommandScope.Default(),
            BotCommandScope.AllPrivateChats(),
            BotCommandScope.AllGroupChats(),
            BotCommandScope.AllChatAdministrators(),
            BotCommandScope.Chat(new ChatId(-1001)),
            BotCommandScope.ChatAdministrators(new ChatId(-1002)),
            BotCommandScope.ChatMember(new ChatId(-1003), 42)
        };

        var bot = CreateBot("support", 100, CommandSyncMode.Replace, scopes);
        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Equal(7, client.SetRequests.Count);

        var scopeTypes = client.SetRequests.Select(GetScopeType).ToArray();

        Assert.Equal(
            [
                BotCommandScopeType.Default,
                BotCommandScopeType.AllPrivateChats,
                BotCommandScopeType.AllGroupChats,
                BotCommandScopeType.AllChatAdministrators,
                BotCommandScopeType.Chat,
                BotCommandScopeType.ChatAdministrators,
                BotCommandScopeType.ChatMember
            ],
            scopeTypes);
    }

    [Fact]
    public async Task StartAsync_WhenOneScopeFails_ContinuesWithTheRemainingScopes()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Fail(BotCommandScope.Default());

        await using var provider = CreateProvider(new BotClient("support", client));
        var logger = new CapturingLogger<BotCommandSyncService>();
        var scopes = new BotCommandScope[]
        {
            BotCommandScope.Default(),
            BotCommandScope.AllPrivateChats()
        };

        var bot = CreateBot("support", 100, CommandSyncMode.Replace, scopes);
        var service = CreateService(provider, logger: logger, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);
        var scope = request.Scope;

        Assert.NotNull(scope);
        Assert.Equal(BotCommandScopeType.AllPrivateChats, scope.Type);

        var entry = Assert.Single(logger.Entries, static entry => entry.Level is LogLevel.Warning);

        Assert.NotNull(entry.Exception);
        Assert.Contains("scope", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_WhenTheTokenIsCancelled_Throws()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(provider, bots: [bot]);
        using var source = new CancellationTokenSource();

        await source.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.StartAsync(source.Token));
    }

    [Fact]
    public async Task StartAsync_WithTwoBots_UsesEachBotsCatalogAndClient()
    {
        // Arrange
        var support = new CommandSyncFakeClient(100);
        var shop = new CommandSyncFakeClient(200);

        await using var provider = CreateProvider(
            new BotClient("support", support),
            new BotClient("shop", shop));

        var supportBot = CreateBot("support", 100, CommandSyncMode.Replace);
        var shopBot = CreateBot("shop", 200, CommandSyncMode.Replace);
        var service = CreateService(
            provider,
            botName => botName switch
            {
                "support" => [new BotCommand("support", "Support command")],
                "shop" => [new BotCommand("shop", "Shop command")],
                _ => []
            },
            bots: [supportBot, shopBot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var supportRequest = Assert.Single(support.SetRequests);
        var shopRequest = Assert.Single(shop.SetRequests);
        var supportCommand = Assert.Single(supportRequest.Commands);
        var shopCommand = Assert.Single(shopRequest.Commands);

        Assert.Equal("support", supportCommand.Command);
        Assert.Equal("shop", shopCommand.Command);
    }

    [Fact]
    public async Task StartAsync_WhenTheBotUsesWebhook_SynchronizesCommands()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = new BotOptions(
            "support",
            BotTransport.Webhook,
            new BotId(100),
            "100:secret",
            "support_bot",
            [],
            new CommandSyncOptions(CommandSyncMode.Replace), null, null);

        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Single(client.SetRequests);
    }

    [Fact]
    public async Task StartAsync_WhenTheBotIsDisabled_DoesNotCallTelegram()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = new BotOptions(
            "support",
            BotTransport.None,
            null,
            null,
            null,
            [],
            new CommandSyncOptions(CommandSyncMode.Replace), null, null);

        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Empty(client.GetRequests);
    }

    private static BotCommandSyncService CreateService(
        ServiceProvider provider,
        Func<string, IReadOnlyList<BotCommand>>? catalog = null,
        ILogger<BotCommandSyncService>? logger = null,
        params BotOptions[] bots)
    {
        return new BotCommandSyncService(
            new TriviumOptions(bots),
            catalog ?? DefaultCatalog,
            provider,
            logger ?? NullLogger<BotCommandSyncService>.Instance);
    }

    private static ServiceProvider CreateProvider(params BotClient[] bots)
    {
        var services = new ServiceCollection();

        services.AddLogging();

        foreach (var bot in bots)
        {
            services.AddKeyedSingleton<ITelegramBotClient>(bot.Name, bot.Client);
        }

        return services.BuildServiceProvider();
    }

    private static BotOptions CreateBot(
        string name,
        long botId,
        CommandSyncMode mode,
        params BotCommandScope[] scopes)
    {
        return new BotOptions(
            name,
            BotTransport.Polling,
            new BotId(botId),
            $"{botId}:secret",
            $"{name}_bot",
            [],
            new CommandSyncOptions(mode, scopes), null, null);
    }

    private static IReadOnlyList<BotCommand> DefaultCatalog(string botName)
    {
        return [new BotCommand("start", "Start the bot")];
    }

    private static BotCommandScopeType GetScopeType(SetMyCommandsRequest request)
    {
        var scope = request.Scope;

        Assert.NotNull(scope);

        return scope.Type;
    }

    private sealed record BotClient(string Name, CommandSyncFakeClient Client);

    private sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        internal List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, exception, formatter(state, exception)));
        }
    }
}
