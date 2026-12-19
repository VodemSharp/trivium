using Microsoft.Extensions.Logging;
using Trivium.Hosting.Logging;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Hosting.Logging;

public sealed class LoggingUpdateErrorHandlerTests
{
    [Fact]
    public async Task HandleAsync_LogsTheBotUpdateRouteAndException()
    {
        // Arrange
        var logger = new CapturingLogger<LoggingUpdateErrorHandler>();
        var handler = new LoggingUpdateErrorHandler(logger);
        var failure = new InvalidOperationException("boom");
        var context = CreateContext();

        // Act
        await handler.HandleAsync(context, failure, CancellationToken.None);

        // Assert
        var entry = Assert.Single(logger.Entries);

        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(failure, entry.Exception);
        Assert.Equal("Update 1 for bot 1 failed on route 0.", entry.Message);
    }

    [Fact]
    public async Task HandleAsync_WhenNothingMatched_LogsWithoutARoute()
    {
        // Arrange
        var logger = new CapturingLogger<LoggingUpdateErrorHandler>();
        var handler = new LoggingUpdateErrorHandler(logger);
        var context = CreateContext(matched: false);

        // Act
        await handler.HandleAsync(context, new InvalidOperationException("boom"), CancellationToken.None);

        // Assert
        var entry = Assert.Single(logger.Entries);

        Assert.Equal("Update 1 for bot 1 failed without a matched route.", entry.Message);
    }

    [Fact]
    public async Task HandleAsync_OpensTheUpdateScopeAroundTheFailure()
    {
        // Arrange
        var logger = new ScopeCapturingLogger<LoggingUpdateErrorHandler>();
        var handler = new LoggingUpdateErrorHandler(logger);

        // Act
        await handler.HandleAsync(CreateContext(), new InvalidOperationException("boom"), CancellationToken.None);

        // Assert
        var scope = Assert.Single(logger.Scopes);
        var values = scope.Values.ToDictionary(static pair => pair.Key, static pair => pair.Value);

        Assert.Equal(1L, values[UpdateLogScope.BotIdKey]);
        Assert.Null(values[UpdateLogScope.BotNameKey]);
        Assert.Equal(1, values[UpdateLogScope.UpdateIdKey]);
        Assert.Equal("Message", values[UpdateLogScope.UpdateKindKey]);
        Assert.Equal("0", values[UpdateLogScope.RouteKey]);
        Assert.True(scope.IsDisposed);
    }

    [Fact]
    public void LoggingUpdateErrorHandler_WhenLoggerIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new LoggingUpdateErrorHandler(null!));

        // Assert
        Assert.Equal("logger", exception.ParamName);
    }

    [Fact]
    public async Task HandleAsync_WhenTheContextIsNull_Throws()
    {
        // Arrange
        var handler = new LoggingUpdateErrorHandler(new CapturingLogger<LoggingUpdateErrorHandler>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler
                .HandleAsync(null!, new InvalidOperationException("boom"), CancellationToken.None)
                .AsTask());

        // Assert
        Assert.Equal("ctx", exception.ParamName);
    }

    [Fact]
    public async Task HandleAsync_WhenTheExceptionIsNull_Throws()
    {
        // Arrange
        var handler = new LoggingUpdateErrorHandler(new CapturingLogger<LoggingUpdateErrorHandler>());

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => handler
                .HandleAsync(CreateContext(), null!, CancellationToken.None)
                .AsTask());

        // Assert
        Assert.Equal("exception", exception.ParamName);
    }

    private static TriviumContext CreateContext(bool matched = true)
    {
        var envelope = UpdateEnvelope.Create(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            UpdateSource.InProcess,
            DateTimeOffset.UnixEpoch);

        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        RouteMatch? resolved = null;

        if (matched)
        {
            resolved = new RouteMatch(
                table.Routes[0],
                CommandArguments.Empty,
                RouteParameters.Empty,
                RouteMatchQuality.Exact);
        }

        return new TriviumContext(
            envelope,
            new FakeTelegramBotClient(),
            new EmptyServiceProvider(),
            CancellationToken.None,
            resolved);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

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

    private sealed record LogEntry(LogLevel Level, Exception? Exception, string Message);

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            return null;
        }
    }
}
