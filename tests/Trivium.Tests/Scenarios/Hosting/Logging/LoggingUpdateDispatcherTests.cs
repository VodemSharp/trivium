using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Hosting.Logging;
using Trivium.Identifiers;
using Trivium.Testing.Builders;

namespace Trivium.Tests.Scenarios.Hosting.Logging;

public sealed class LoggingUpdateDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_WhenTheKindIsUnknown_LogsAWarningWithTheUpdateScope()
    {
        // Arrange
        var inner = new RecordingDispatcher(DispatchResult.Dispatched);
        var logger = new ScopeCapturingLogger<LoggingUpdateDispatcher>();
        var dispatcher = new LoggingUpdateDispatcher(inner, "main", logger);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(100),
            UpdateBuilder.CreateUnknown(updateId: 7),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.True(inner.Called);
        Assert.Equal(IngressMode.Run, inner.IngressMode);

        var entry = Assert.Single(logger.Entries);

        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal("UnknownUpdateReceived", entry.EventId.Name);
        Assert.Equal("Update 7 for bot main (100) has an unrecognized update kind.", entry.Message);

        var scope = Assert.Single(logger.Scopes);
        var values = scope.Values.ToDictionary(static pair => pair.Key, static pair => pair.Value);

        Assert.Equal(100L, values[UpdateLogScope.BotIdKey]);
        Assert.Equal("main", values[UpdateLogScope.BotNameKey]);
        Assert.Equal(7, values[UpdateLogScope.UpdateIdKey]);
        Assert.Equal("Unknown", values[UpdateLogScope.UpdateKindKey]);
        Assert.Null(values[UpdateLogScope.RouteKey]);
        Assert.True(scope.IsDisposed);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheKindIsKnown_DoesNotLogAndReturnsTheInnerVerdict()
    {
        // Arrange
        var inner = new RecordingDispatcher(DispatchResult.Acknowledged);
        var logger = new ScopeCapturingLogger<LoggingUpdateDispatcher>();
        var dispatcher = new LoggingUpdateDispatcher(inner, "main", logger);
        var update = UpdateBuilder.CreateMessage();

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(100),
            update,
            IngressMode.Skip,
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Acknowledged, result);
        Assert.True(inner.Called);
        Assert.Same(update, inner.Update);
        Assert.Equal(new BotId(100), inner.BotId);
        Assert.Equal(IngressMode.Skip, inner.IngressMode);
        Assert.Empty(logger.Entries);
        Assert.Empty(logger.Scopes);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheUpdateIsNull_Throws()
    {
        // Arrange
        var dispatcher = new LoggingUpdateDispatcher(
            new RecordingDispatcher(DispatchResult.Dispatched),
            "main",
            new ScopeCapturingLogger<LoggingUpdateDispatcher>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => dispatcher.DispatchAsync(new BotId(100), null!, CancellationToken.None).AsTask());

        // Assert
        Assert.Equal("update", exception.ParamName);
    }

    private sealed class RecordingDispatcher(DispatchResult result) : IUpdateDispatcher
    {
        internal bool Called { get; private set; }
        internal BotId BotId { get; private set; }
        internal Update? Update { get; private set; }
        internal IngressMode IngressMode { get; private set; }

        public ValueTask<DispatchResult> DispatchAsync(BotId botId, Update update, CancellationToken ct)
        {
            return DispatchAsync(botId, update, IngressMode.Run, ct);
        }

        public ValueTask<DispatchResult> DispatchAsync(
            BotId botId,
            Update update,
            IngressMode ingressMode,
            CancellationToken ct)
        {
            Called = true;
            BotId = botId;
            Update = update;
            IngressMode = ingressMode;

            return ValueTask.FromResult(result);
        }
    }
}
