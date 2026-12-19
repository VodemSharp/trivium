using Trivium.Bots;
using Trivium.Hosting.Logging;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Hosting.Logging;

public sealed class UpdateLogScopeMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_OpensAScopeWithTheBotUpdateKindAndRoute()
    {
        // Arrange
        var logger = new ScopeCapturingLogger<UpdateLogScopeMiddleware>();
        var middleware = new UpdateLogScopeMiddleware(logger);

        // Act
        await middleware.InvokeAsync(
            CreateContext(),
            static _ => ValueTask.CompletedTask);

        // Assert
        var scope = Assert.Single(logger.Scopes);
        var values = scope.Values.ToDictionary(static pair => pair.Key, static pair => pair.Value);

        Assert.Equal(100L, values[UpdateLogScope.BotIdKey]);
        Assert.Equal("support", values[UpdateLogScope.BotNameKey]);
        Assert.Equal(1, values[UpdateLogScope.UpdateIdKey]);
        Assert.Equal("Message", values[UpdateLogScope.UpdateKindKey]);
        Assert.Equal("Start", values[UpdateLogScope.RouteKey]);
        Assert.True(scope.IsDisposed);
    }

    [Fact]
    public async Task InvokeAsync_RunsTheRestOfThePipeline()
    {
        // Arrange
        var middleware = new UpdateLogScopeMiddleware(new ScopeCapturingLogger<UpdateLogScopeMiddleware>());
        var invoked = false;

        // Act
        await middleware.InvokeAsync(
            CreateContext(),
            _ =>
            {
                invoked = true;

                return ValueTask.CompletedTask;
            });

        // Assert
        Assert.True(invoked);
    }

    [Fact]
    public async Task InvokeAsync_WhenTheUpdateHasNoRouteName_UsesTheRouteId()
    {
        // Arrange
        var logger = new ScopeCapturingLogger<UpdateLogScopeMiddleware>();
        var middleware = new UpdateLogScopeMiddleware(logger);

        // Act
        await middleware.InvokeAsync(
            CreateContext(routeName: null),
            static _ => ValueTask.CompletedTask);

        // Assert
        var scope = Assert.Single(logger.Scopes);
        var values = scope.Values.ToDictionary(static pair => pair.Key, static pair => pair.Value);

        Assert.Equal("0", values[UpdateLogScope.RouteKey]);
    }

    [Fact]
    public async Task InvokeAsync_WhenThePipelineThrows_DisposesTheScope()
    {
        // Arrange
        var logger = new ScopeCapturingLogger<UpdateLogScopeMiddleware>();
        var middleware = new UpdateLogScopeMiddleware(logger);

        // Act
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware
                .InvokeAsync(CreateContext(), static _ => throw new InvalidOperationException("boom"))
                .AsTask());

        // Assert
        var scope = Assert.Single(logger.Scopes);

        Assert.True(scope.IsDisposed);
    }

    private static TriviumContext CreateContext(string? routeName = "Start")
    {
        var envelope = UpdateEnvelope.Create(
            new BotId(100),
            UpdateBuilder.CreateMessage(),
            UpdateSource.InProcess,
            DateTimeOffset.UnixEpoch);

        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = routeName
        };

        var table = TriviumRouteTable.Create([route]);
        var match = new RouteMatch(
            table.Routes[0],
            CommandArguments.Empty,
            RouteParameters.Empty,
            RouteMatchQuality.Exact);

        return new TriviumContext(
            envelope,
            new FakeTelegramBotClient(100),
            new EmptyServiceProvider(),
            CancellationToken.None,
            match,
            new BotInfo("support", new BotId(100), "support_bot"));
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            return null;
        }
    }
}
