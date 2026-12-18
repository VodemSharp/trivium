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
using Trivium.Routing;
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
    public async Task StartAsync_WhenMissingOnlyAndTheScopeIsEmpty_AddsTheManifest()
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
    public async Task StartAsync_WhenReplaceAndTheManifestIsEmpty_DeletesCommands()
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
    public async Task StartAsync_WhenMissingOnlyAndTheManifestIsEmpty_DoesNotCallTelegram()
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
    public async Task StartAsync_WithTwoBots_UsesEachBotsManifestAndClient()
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
                "support" => [new CommandManifestEntry("support", "Support command")],
                "shop" => [new CommandManifestEntry("shop", "Shop command")],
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
            new CommandSyncOptions(CommandSyncMode.Replace), null, null, 3, TimeSpan.FromSeconds(60));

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
            new CommandSyncOptions(CommandSyncMode.Replace), null, null, 3, TimeSpan.FromSeconds(60));

        var service = CreateService(provider, bots: [bot]);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Empty(client.GetRequests);
    }


    [Fact]
    public async Task StartAsync_WhenManifestHasTranslations_SynchronizesEachLanguage()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(
            provider,
            _ =>
            [
                new CommandManifestEntry("start", "Start the bot"),
                new CommandManifestEntry("start", "Starte den Bot", language: "de")
            ],
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Equal(2, client.SetRequests.Count);

        var defaultRequest = Assert.Single(client.SetRequests, static request => request.LanguageCode is null);
        var germanRequest = Assert.Single(client.SetRequests, static request => request.LanguageCode == "de");
        var defaultCommand = Assert.Single(defaultRequest.Commands);
        var germanCommand = Assert.Single(germanRequest.Commands);

        Assert.Equal("Start the bot", defaultCommand.Description);
        Assert.Equal("Starte den Bot", germanCommand.Description);
    }

    [Fact]
    public async Task StartAsync_WhenManifestHasScopedEntries_SynchronizesOnlyMatchingScopes()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));

        var scopes = new BotCommandScope[]
        {
            BotCommandScope.Default(),
            BotCommandScope.AllGroupChats()
        };

        var bot = CreateBot("support", 100, CommandSyncMode.Replace, scopes);
        var service = CreateService(
            provider,
            _ =>
            [
                new CommandManifestEntry("start", "Start the bot"),
                new CommandManifestEntry("admin", "Admin only", BotCommandScopeType.AllGroupChats),
                new CommandManifestEntry("private", "Private only", BotCommandScopeType.AllPrivateChats)
            ],
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Equal(2, client.SetRequests.Count);

        var defaultRequest = Assert.Single(
            client.SetRequests,
            static request => request.Scope is { Type: BotCommandScopeType.Default });

        var groupRequest = Assert.Single(
            client.SetRequests,
            static request => request.Scope is { Type: BotCommandScopeType.AllGroupChats });

        Assert.Equal(["start"], defaultRequest.Commands.Select(static command => command.Command));
        Assert.Equal(["start", "admin"], groupRequest.Commands.Select(static command => command.Command));
    }

    [Fact]
    public async Task StartAsync_WithTwoLanguagesAndTwoScopes_SynchronizesEachPair()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));

        var scopes = new BotCommandScope[]
        {
            BotCommandScope.Default(),
            BotCommandScope.AllGroupChats()
        };

        var bot = CreateBot("support", 100, CommandSyncMode.Replace, scopes);
        var service = CreateService(
            provider,
            _ =>
            [
                new CommandManifestEntry("start", "Start the bot"),
                new CommandManifestEntry("start", "Starte den Bot", language: "de"),
                new CommandManifestEntry("admin", "Admin only", BotCommandScopeType.AllGroupChats),
                new CommandManifestEntry(
                    "admin",
                    "Nur Administratoren",
                    BotCommandScopeType.AllGroupChats,
                    language: "de")
            ],
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Equal(4, client.SetRequests.Count);

        var defaultEnglish = GetRequest(client, BotCommandScopeType.Default, languageCode: null);
        var defaultGerman = GetRequest(client, BotCommandScopeType.Default, languageCode: "de");
        var groupEnglish = GetRequest(client, BotCommandScopeType.AllGroupChats, languageCode: null);
        var groupGerman = GetRequest(client, BotCommandScopeType.AllGroupChats, languageCode: "de");

        var defaultEnglishCommand = Assert.Single(defaultEnglish.Commands);
        var defaultGermanCommand = Assert.Single(defaultGerman.Commands);
        var groupEnglishAdmin = groupEnglish.Commands.ElementAt(1);
        var groupGermanAdmin = groupGerman.Commands.ElementAt(1);

        Assert.Equal(["start"], defaultEnglish.Commands.Select(static command => command.Command));
        Assert.Equal("Start the bot", defaultEnglishCommand.Description);
        Assert.Equal("Starte den Bot", defaultGermanCommand.Description);
        Assert.Equal(["start", "admin"], groupEnglish.Commands.Select(static command => command.Command));
        Assert.Equal("Admin only", groupEnglishAdmin.Description);
        Assert.Equal("Nur Administratoren", groupGermanAdmin.Description);
    }

    [Fact]
    public async Task StartAsync_WhenLocalizerIsRegistered_UsesLocalizedDescriptionsAndFallsBack()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        var localizer = new StubDescriptionLocalizer(
            (command, languageCode) => (command, languageCode) switch
            {
                ("start", "de") => "Starte lokalisiert",
                _ => null
            });

        await using var provider = CreateProviderWithLocalizer(localizer, new BotClient("support", client));
        var options = new CommandSyncOptions(CommandSyncMode.Replace).WithLanguages(["de"]);
        var bot = CreateBot("support", 100, options);
        var service = CreateService(
            provider,
            _ =>
            [
                new CommandManifestEntry("start", "Start fallback"),
                new CommandManifestEntry("start", "Starte den Bot", language: "de"),
                new CommandManifestEntry("help", "Help fallback"),
                new CommandManifestEntry("plain", "Plain command")
            ],
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Equal(2, client.SetRequests.Count);

        var defaultRequest = Assert.Single(client.SetRequests, static request => request.LanguageCode is null);
        var germanRequest = Assert.Single(client.SetRequests, static request => request.LanguageCode == "de");
        var defaultCommands = defaultRequest.Commands.ToDictionary(static command => command.Command);
        var germanCommands = germanRequest.Commands.ToDictionary(static command => command.Command);

        Assert.Equal("Start fallback", defaultCommands["start"].Description);
        Assert.Equal("Starte lokalisiert", germanCommands["start"].Description);
        Assert.Equal("Help fallback", defaultCommands["help"].Description);
        Assert.Equal("Help fallback", germanCommands["help"].Description);
        Assert.Equal("Plain command", germanCommands["plain"].Description);
        Assert.Contains(localizer.Requests, static request => request is { Command: "start", LanguageCode: null });
        Assert.Contains(localizer.Requests, static request => request is { Command: "start", LanguageCode: "de" });
    }

    [Fact]
    public async Task StartAsync_WhenTheLocalizerFailsForOneLanguage_ContinuesWithTheOtherLanguage()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        var localizer = new StubDescriptionLocalizer(
            (_, languageCode) => languageCode == "de"
                ? throw new InvalidOperationException("Localization failed.")
                : null);

        await using var provider = CreateProviderWithLocalizer(localizer, new BotClient("support", client));
        var logger = new CapturingLogger<BotCommandSyncService>();
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(
            provider,
            _ =>
            [
                new CommandManifestEntry("start", "Start the bot"),
                new CommandManifestEntry("start", "Starte den Bot", language: "de")
            ],
            logger: logger,
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);

        Assert.Null(request.LanguageCode);
        Assert.Contains(logger.Entries, static entry => entry.Level is LogLevel.Warning);
    }

    [Fact]
    public async Task StartAsync_WhenAnEntryIsEphemeral_PreservesTheFlag()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(
            provider,
            _ => [new CommandManifestEntry("start", "Start the bot", ephemeral: true)],
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);
        var command = Assert.Single(request.Commands);

        Assert.True(command.IsEphemeral);
    }

    [Fact]
    public async Task StartAsync_WhenOneLanguageFails_ContinuesWithTheRemainingLanguage()
    {
        // Arrange
        var client = new CommandSyncFakeClient(100);
        client.Fail(null, "de");

        await using var provider = CreateProvider(new BotClient("support", client));
        var bot = CreateBot("support", 100, CommandSyncMode.Replace);
        var service = CreateService(
            provider,
            _ =>
            [
                new CommandManifestEntry("start", "Start the bot"),
                new CommandManifestEntry("start", "Starte den Bot", language: "de")
            ],
            bots: [bot]);

        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.SetRequests);

        Assert.Null(request.LanguageCode);
    }

    private static BotCommandSyncService CreateService(
        ServiceProvider provider,
        Func<string, IReadOnlyList<CommandManifestEntry>>? manifest = null,
        ILogger<BotCommandSyncService>? logger = null,
        params BotOptions[] bots)
    {
        return new BotCommandSyncService(
            new TriviumOptions(bots),
            manifest ?? DefaultManifest,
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

    private static ServiceProvider CreateProviderWithLocalizer(
        ICommandDescriptionLocalizer localizer,
        params BotClient[] bots)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton(localizer);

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
        return CreateBot(name, botId, new CommandSyncOptions(mode, scopes));
    }

    private static BotOptions CreateBot(string name, long botId, CommandSyncOptions options)
    {
        return new BotOptions(
            name,
            BotTransport.Polling,
            new BotId(botId),
            $"{botId}:secret",
            $"{name}_bot",
            [],
            options, null, null, 3, TimeSpan.FromSeconds(60));
    }

    private static IReadOnlyList<CommandManifestEntry> DefaultManifest(string botName)
    {
        return [new CommandManifestEntry("start", "Start the bot")];
    }

    private static SetMyCommandsRequest GetRequest(
        CommandSyncFakeClient client,
        BotCommandScopeType scopeType,
        string? languageCode)
    {
        return Assert.Single(
            client.SetRequests,
            request => request.Scope is { Type: var type }
                && type == scopeType
                && string.Equals(
                    request.LanguageCode ?? string.Empty,
                    languageCode ?? string.Empty,
                    StringComparison.Ordinal));
    }

    private static BotCommandScopeType GetScopeType(SetMyCommandsRequest request)
    {
        var scope = request.Scope;

        Assert.NotNull(scope);

        return scope.Type;
    }

    private sealed record BotClient(string Name, CommandSyncFakeClient Client);

    private sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

    private sealed class StubDescriptionLocalizer(
        Func<string, string?, string?> resolve) : ICommandDescriptionLocalizer
    {
        internal List<DescriptionRequest> Requests { get; } = [];

        public ValueTask<string?> ResolveDescriptionAsync(string command, string? languageCode, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            Requests.Add(new DescriptionRequest(command, languageCode));

            return ValueTask.FromResult(resolve(command, languageCode));
        }
    }

    private sealed record DescriptionRequest(string Command, string? LanguageCode);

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
