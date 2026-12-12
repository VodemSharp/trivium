using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot.Requests;
using Trivium.Bots;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing;
using Trivium.Updates;

namespace Trivium.Tests.Testing;

public sealed class TriviumTestHostTests
{
    [Fact]
    public async Task DispatchAsync_WhenARouteMatches_ReachesTheFakeClient()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, ct) => new ValueTask(ctx.SendAsync("hello", ct)))
            .Build();

        // Act
        var result = await host.DispatchAsync(UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        var request = Assert.Single(host.Client.Requests.OfType<SendMessageRequest>());

        Assert.Equal("hello", request.Text);
        Assert.Equal(1, request.ChatId.Identifier);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheHostHasTheRoutesBotName_ReachesTheHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var table = TriviumRouteTable.Create([route]);
        var invoked = false;

        await using var host = new TriviumTestHostBuilder(table)
            .WithBotName("main")
            .AddHandler(route, (_, _) =>
            {
                invoked = true;

                return ValueTask.CompletedTask;
            })
            .Build();

        // Act
        await host.DispatchAsync(UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.True(invoked);
    }

    [Fact]
    public async Task DispatchAsync_ExposesTheBotContextToScopedServices()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        BotInfo? captured = null;

        await using var host = new TriviumTestHostBuilder(table)
            .WithBotName("main")
            .WithBotId(100)
            .AddHandler(route, (ctx, _) =>
            {
                var accessor = ctx.Services.GetRequiredService<IBotContextAccessor>();

                captured = accessor.BotInfo;

                return ValueTask.CompletedTask;
            })
            .Build();

        // Act
        await host.DispatchAsync(UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.NotNull(captured);
        Assert.Equal("main", captured.Name);
        Assert.Equal(new BotId(100), captured.Id);
    }

    [Fact]
    public async Task DispatchAsync_ResolvesScopedServicesPerUpdate()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/ping");
        var table = TriviumRouteTable.Create([route]);
        var resolved = new List<ProbeService>();

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, _) =>
            {
                resolved.Add(ctx.Services.GetRequiredService<ProbeService>());

                return ValueTask.CompletedTask;
            })
            .ConfigureServices(services => services.AddScoped<ProbeService>())
            .Build();

        // Act
        await host.DispatchAsync(UpdateBuilder.CreateMessage("/ping"), CancellationToken.None);
        await host.DispatchAsync(UpdateBuilder.CreateMessage("/ping"), CancellationToken.None);

        // Assert
        Assert.Equal(2, resolved.Count);
        Assert.NotSame(resolved[0], resolved[1]);

        foreach (var service in resolved)
        {
            Assert.True(service.IsDisposed);
        }
    }

    [Fact]
    public async Task DispatchAsync_StampsTheEnvelopeWithTheProvidedClock()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/time");
        var table = TriviumRouteTable.Create([route]);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        var receivedAt = default(DateTimeOffset);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (ctx, _) =>
            {
                receivedAt = ctx.Envelope.ReceivedAt;

                return ValueTask.CompletedTask;
            })
            .WithTimeProvider(clock)
            .Build();

        // Act
        await host.DispatchAsync(UpdateBuilder.CreateMessage("/time"), CancellationToken.None);

        // Assert
        Assert.Equal(clock.GetUtcNow(), receivedAt);
    }

    [Fact]
    public void Build_WhenAHandlerRouteIsNotInTheTable_Throws()
    {
        // Arrange
        var table = TriviumRouteTable.Create([new MessageRoute(UpdateKind.Message, "/start")]);

        var stranger = new MessageRoute(UpdateKind.Message, "/other")
        {
            Name = "stranger"
        };

        var builder = new TriviumTestHostBuilder(table)
            .AddHandler(stranger, (_, _) => ValueTask.CompletedTask);

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(builder.Build);

        // Assert
        Assert.Contains("'stranger'", exception.Message);
    }

    private sealed class ProbeService : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }
}
