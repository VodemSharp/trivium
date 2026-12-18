using Microsoft.Extensions.Logging;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Logging;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Hosting.Logging;

public sealed class StartupBannerServiceTests
{
    [Fact]
    public async Task StartAsync_LogsTheBotsTransportsRoutesAndVersionWithoutSecrets()
    {
        // Arrange
        var registry = new BotRegistry(
        [
            CreateDescriptor("support", BotTransport.Polling, 100),
            CreateDescriptor("shop", BotTransport.Webhook, 200)
        ]);

        var table = TriviumRouteTable.Create([new MessageRoute(UpdateKind.Message, "/start")]);
        var logger = new CapturingLogger<StartupBannerService>();
        var service = new StartupBannerService(registry, table, logger);

        // Act
        await service.StartAsync(TestContext.Current.CancellationToken);

        // Assert
        var entry = Assert.Single(logger.Entries);

        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.Contains("Trivium", entry.Message, StringComparison.Ordinal);
        Assert.Contains("2 bot(s)", entry.Message, StringComparison.Ordinal);
        Assert.Contains("1 route(s)", entry.Message, StringComparison.Ordinal);
        Assert.Contains("support (Polling)", entry.Message, StringComparison.Ordinal);
        Assert.Contains("shop (Webhook)", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", entry.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static BotDescriptor CreateDescriptor(string name, BotTransport transport, long botId)
    {
        return new BotDescriptor(new BotOptions(
            name,
            transport,
            new BotId(botId),
            $"{botId}:secret",
            $"{name}_bot",
            [],
            new CommandSyncOptions(CommandSyncMode.None), null, null, 3, TimeSpan.FromSeconds(60)));
    }

    private sealed record LogEntry(LogLevel Level, string Message);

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
            Entries.Add(new LogEntry(logLevel, formatter(state, exception)));
        }
    }
}
