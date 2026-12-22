using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Bots;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Harness;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Testing;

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

        host.Client.Enqueue(new Message
        {
            Id = 1,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 1,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        });

        // Act
        var result = await host.DispatchAsync(UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        var request = Assert.Single(host.Client.Requests.OfType<SendMessageRequest>());

        Assert.Equal("hello", request.Text);
        var chatId = request.ChatId;

        Assert.NotNull(chatId);
        Assert.Equal(1, chatId.Identifier);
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

    [Fact]
    public async Task Build_ExposesTheRootServiceProvider()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);

        // Act
        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (_, _) => ValueTask.CompletedTask)
            .Build();

        // Assert
        Assert.NotNull(host.Services);
    }

    [Fact]
    public async Task DispatchAsync_WithBuilderConfiguration_AppliesGuardsMiddlewareIngressAndErrorHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/go");
        var table = TriviumRouteTable.Create([route]);
        var guardCalled = false;
        var middlewareCalled = false;
        var ingressCalled = false;
        var handlerCalled = false;

        var guard = new DelegateGuard((_, _) =>
        {
            guardCalled = true;

            return new ValueTask<GuardResult>(GuardResult.Allow);
        });

        var middleware = new DelegateMiddleware((ctx, next) =>
        {
            middlewareCalled = true;

            return next(ctx);
        });

        var ingress = new UpdateIngress([
            new DelegateIngressFilter((_, _, _) =>
            {
                ingressCalled = true;

                return IngressOutcome.Continue;
            })
        ]);

        var errorHandler = new DelegateErrorHandler((_, _, _) => ValueTask.CompletedTask);

        await using var host = new TriviumTestHostBuilder(table)
            .AddHandler(route, (_, _) => { handlerCalled = true; return ValueTask.CompletedTask; })
            .UseGuards(guard)
            .UseMiddleware(middleware)
            .UseIngress(ingress)
            .UseErrorHandler(errorHandler)
            .WithBotUsername("my_bot")
            .Build();

        // Act
        await host.DispatchAsync(UpdateBuilder.CreateMessage("/go"), CancellationToken.None);

        // Assert
        Assert.True(guardCalled);
        Assert.True(middlewareCalled);
        Assert.True(ingressCalled);
        Assert.True(handlerCalled);
    }

    private sealed class DelegateGuard(Func<TriviumContext, CancellationToken, ValueTask<GuardResult>> evaluate)
        : IUpdateGuard
    {
        public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
        {
            return evaluate(ctx, ct);
        }
    }

    private sealed class DelegateMiddleware(
        Func<TriviumContext, UpdatePipeline, ValueTask> invoke) : IUpdateMiddleware
    {
        public ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
        {
            return invoke(ctx, pipeline);
        }
    }

    private sealed class DelegateErrorHandler(
        Func<TriviumContext, Exception, CancellationToken, ValueTask> handle) : IUpdateErrorHandler
    {
        public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
        {
            return handle(ctx, exception, ct);
        }
    }

    private sealed class DelegateIngressFilter(
        Func<BotId, Update, CancellationToken, IngressOutcome> filter) : IUpdateIngressFilter
    {
        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return new ValueTask<IngressOutcome>(filter(botId, update, ct));
        }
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
