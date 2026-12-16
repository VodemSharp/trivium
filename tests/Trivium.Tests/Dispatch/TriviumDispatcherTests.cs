using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Bots;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing;
using Trivium.Updates;

namespace Trivium.Tests.Dispatch;

public sealed class TriviumDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_RoutesAMessageToItsHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        TriviumContext? handled = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            handled = ctx;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.NotNull(handled);

        var match = Assert.IsType<RouteMatch>(handled.Match);

        Assert.Same(route, match.Route);
        Assert.Equal(RouteMatchQuality.Exact, match.Quality);
        Assert.Equal(UpdateKind.Message, handled.Envelope.Kind);
    }

    [Fact]
    public async Task DispatchAsync_PopulatesTheBotInfoOnTheContext()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        TriviumContext? handled = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            handled = ctx;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(
            table,
            invoker,
            botName: "main",
            botUsernameAliases: ["OldBot"]);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.NotNull(handled);

        var info = handled.BotInfo;

        Assert.NotNull(info);
        Assert.Equal("main", info.Name);
        Assert.Equal(new BotId(1), info.Id);
        Assert.Equal("TestBot", info.Username);
        Assert.Equal(["OldBot"], info.UsernameAliases);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheMentionUsesAnAlias_NormalizesIt()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoked = false;
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker, botUsernameAliases: ["OldBot"]);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage("/start@OldBot"),
            CancellationToken.None);

        // Assert
        Assert.True(invoked);
    }

    [Fact]
    public async Task DispatchAsync_WhenNothingMatches_DoesNotInvokeTheHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoked = false;
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery(),
            CancellationToken.None);

        // Assert
        Assert.False(invoked);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenNoTemplateMatches_UsesTheDefaultRoute()
    {
        // Arrange
        var route = new DefaultRoute(UpdateKind.Message);
        var table = TriviumRouteTable.Create([route]);
        RouteMatch? matched = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            matched = ctx.Match;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage("hello"), CancellationToken.None);

        // Assert
        Assert.NotNull(matched);
        Assert.Equal(RouteMatchQuality.Default, matched.Quality);
    }

    [Fact]
    public async Task DispatchAsync_WhenNoRouteExists_UsesTheFallback()
    {
        // Arrange
        var route = new FallbackRoute();
        var table = TriviumRouteTable.Create([route]);
        RouteMatch? matched = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            matched = ctx.Match;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery(),
            CancellationToken.None);

        // Assert
        Assert.NotNull(matched);
        Assert.Equal(RouteMatchQuality.Fallback, matched.Quality);
    }

    [Fact]
    public async Task DispatchAsync_WhenAGuardDenies_StopsBeforeMiddleware()
    {
        // Arrange
        var log = new List<string>();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            log.Add("handler");

            return ValueTask.CompletedTask;
        });

        var guard = new DelegateGuard(_ =>
        {
            log.Add("guard");

            return GuardResult.Deny("not allowed");
        });

        var middleware = new DelegateMiddleware((ctx, pipeline) =>
        {
            log.Add("middleware");

            return pipeline(ctx);
        });

        var dispatcher = CreateDispatcher(table, invoker, guards: [guard], middleware: [middleware]);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(["guard"], log);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenARouteGuardDenies_StopsBeforeMiddleware()
    {
        // Arrange
        var log = new List<string>();
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Guards =
            [
                new DelegateGuard(_ =>
                {
                    log.Add("route-guard");

                    return GuardResult.Deny("state missing");
                })
            ]
        };

        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            log.Add("handler");

            return ValueTask.CompletedTask;
        });

        var guard = new DelegateGuard(_ =>
        {
            log.Add("global-guard");

            return GuardResult.Allow;
        });

        var dispatcher = CreateDispatcher(table, invoker, guards: [guard]);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(["global-guard", "route-guard"], log);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_RunsMiddlewareAroundTheHandlerInOrder()
    {
        // Arrange
        var log = new List<string>();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            log.Add("handler");

            return ValueTask.CompletedTask;
        });

        var middleware = new DelegateMiddleware(async (ctx, pipeline) =>
        {
            log.Add("before");
            await pipeline(ctx);
            log.Add("after");
        });

        var dispatcher = CreateDispatcher(table, invoker, middleware: [middleware]);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(["before", "handler", "after"], log);
    }

    [Fact]
    public async Task DispatchAsync_WhenMiddlewareShortCircuits_SkipsTheHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoked = false;
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var middleware = new DelegateMiddleware((_, _) => ValueTask.CompletedTask);
        var dispatcher = CreateDispatcher(table, invoker, middleware: [middleware]);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.False(invoked);
    }

    [Fact]
    public async Task DispatchAsync_CreatesOneScopePerUpdateAndDisposesIt()
    {
        // Arrange
        var scopes = new TrackingScopeFactory();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var dispatcher = CreateDispatcher(table, invoker, scopes: scopes);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(1, scopes.Created);
        Assert.Equal(1, scopes.Disposed);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheRouteServesAnotherBot_DoesNotInvokeTheHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var table = TriviumRouteTable.Create([route]);
        var invoked = false;
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker, botName: "admin");

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.False(invoked);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheFallbackIsScoped_UsesTheBotsFallback()
    {
        // Arrange
        var route = new CallbackQueryRoute("menu:{id}");
        var main = new FallbackRoute
        {
            Bots = ["main"]
        };

        var admin = new FallbackRoute
        {
            Bots = ["admin"]
        };

        var table = TriviumRouteTable.Create([route, main, admin]);
        var mainInvoked = false;
        var adminInvoked = false;
        var handlers = new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
        {
            [route.Id] = (_, _) => throw new CallbackDataDecodeException(
                typeof(string),
                CallbackDataDecodeFailure.Malformed),
            [main.Id] = (_, _) =>
            {
                mainInvoked = true;

                return ValueTask.CompletedTask;
            },
            [admin.Id] = (_, _) =>
            {
                adminInvoked = true;

                return ValueTask.CompletedTask;
            }
        };

        var invoker = new DictionaryHandlerInvoker(handlers);
        var dispatcher = CreateDispatcher(table, invoker, botName: "admin");

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery("menu:42"),
            CancellationToken.None);

        // Assert
        Assert.False(mainInvoked);
        Assert.True(adminInvoked);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheHandlerThrows_ReportsToTheErrorHandler()
    {
        // Arrange
        var failure = new InvalidOperationException("boom");
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => throw failure);
        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, errorHandler: errors);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Failed, result);
        Assert.Same(failure, errors.Exception);
    }

    [Fact]
    public async Task DispatchAsync_WhenCallbackDataCannotBeDecoded_InvokesTheFallback()
    {
        // Arrange
        var route = new CallbackQueryRoute("menu:{id}");
        var fallback = new FallbackRoute();
        var table = TriviumRouteTable.Create([route, fallback]);
        TriviumContext? fallbackContext = null;

        var handlers = new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
        {
            [route.Id] = (_, _) => throw new CallbackDataDecodeException(
                typeof(string),
                CallbackDataDecodeFailure.Malformed),
            [fallback.Id] = (ctx, _) =>
            {
                fallbackContext = ctx;

                return ValueTask.CompletedTask;
            }
        };

        var invoker = new DictionaryHandlerInvoker(handlers);
        var errors = new CapturingErrorHandler();
        var middlewareRuns = 0;
        var middleware = new DelegateMiddleware(async (ctx, pipeline) =>
        {
            middlewareRuns++;
            ctx.Items["marker"] = "middleware";

            await pipeline(ctx);
        });

        var dispatcher = CreateDispatcher(table, invoker, middleware: [middleware], errorHandler: errors);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery("menu:42"),
            CancellationToken.None);

        // Assert
        Assert.Equal(1, middlewareRuns);
        Assert.Null(errors.Exception);
        Assert.NotNull(fallbackContext);
        Assert.Same(fallback, fallbackContext.Match?.Route);
        Assert.Equal(RouteMatchQuality.Fallback, fallbackContext.Match?.Quality);
        Assert.Equal("middleware", fallbackContext.Items["marker"]);
        Assert.True(fallbackContext.Arguments.IsEmpty);
    }

    [Fact]
    public async Task DispatchAsync_WhenCallbackDataCannotBeDecodedWithoutAFallback_ReportsIt()
    {
        // Arrange
        var route = new CallbackQueryRoute("menu:{id}");
        var table = TriviumRouteTable.Create([route]);

        var invoker = CreateInvoker(
            route,
            (_, _) => throw new CallbackDataDecodeException(typeof(string), CallbackDataDecodeFailure.Malformed));

        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, errorHandler: errors);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery("menu:42"),
            CancellationToken.None);

        // Assert
        Assert.IsType<CallbackDataDecodeException>(errors.Exception);
        Assert.Same(route, errors.Context?.Match?.Route);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheFallbackHandlerThrows_ReportsTheFallbackFailure()
    {
        // Arrange
        var failure = new InvalidOperationException("fallback");
        var route = new CallbackQueryRoute("menu:{id}");
        var fallback = new FallbackRoute();
        var table = TriviumRouteTable.Create([route, fallback]);

        var handlers = new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
        {
            [route.Id] = (_, _) => throw new CallbackDataDecodeException(
                typeof(string),
                CallbackDataDecodeFailure.Malformed),
            [fallback.Id] = (_, _) => throw failure
        };

        var invoker = new DictionaryHandlerInvoker(handlers);
        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, errorHandler: errors);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery("menu:42"),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Failed, result);
        Assert.Same(failure, errors.Exception);
        Assert.Same(fallback, errors.Context?.Match?.Route);
    }

    [Fact]
    public async Task DispatchAsync_WhenANonDecodeExceptionEscapes_DoesNotInvokeTheFallback()
    {
        // Arrange
        var failure = new InvalidOperationException("handler");
        var route = new CallbackQueryRoute("menu:{id}");
        var fallback = new FallbackRoute();
        var table = TriviumRouteTable.Create([route, fallback]);
        var fallbackInvoked = false;

        var handlers = new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
        {
            [route.Id] = (_, _) => throw failure,
            [fallback.Id] = (_, _) =>
            {
                fallbackInvoked = true;

                return ValueTask.CompletedTask;
            }
        };

        var invoker = new DictionaryHandlerInvoker(handlers);
        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, errorHandler: errors);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery("menu:42"),
            CancellationToken.None);

        // Assert
        Assert.False(fallbackInvoked);
        Assert.Same(failure, errors.Exception);
    }

    [Fact]
    public async Task DispatchAsync_WhenCancellationEscapes_DoesNotReportItAsAnError()
    {
        // Arrange
        var cancellation = new OperationCanceledException();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => throw cancellation);
        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, errorHandler: errors);

        // Act
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(() => dispatcher
            .DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None)
            .AsTask());

        // Assert
        Assert.Same(cancellation, exception);
        Assert.Null(errors.Exception);
    }

    [Fact]
    public async Task DispatchAsync_WithoutAnErrorHandler_LetsTheExceptionEscape()
    {
        // Arrange
        var failure = new InvalidOperationException("boom");
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => throw failure);
        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => dispatcher
            .DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None)
            .AsTask());

        // Assert
        Assert.Same(failure, exception);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheBotIsNotRegistered_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        var exception = await Assert.ThrowsAsync<TriviumConfigurationException>(() => dispatcher
            .DispatchAsync(new BotId(2), UpdateBuilder.CreateMessage(), CancellationToken.None)
            .AsTask());

        // Assert
        Assert.Contains("not registered", exception.Message);
    }

    [Fact]
    public async Task DispatchAsync_WhenAnIngressFilterAcknowledges_StopsBeforeRouting()
    {
        // Arrange
        var scopes = new TrackingScopeFactory();
        var invoked = false;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var ingress = new UpdateIngress([new DelegateIngressFilter((_, _, _) => IngressOutcome.Acknowledge)]);
        var dispatcher = CreateDispatcher(table, invoker, scopes: scopes, ingress: ingress);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.False(invoked);
        Assert.Equal(0, scopes.Created);
        Assert.Equal(DispatchResult.Acknowledged, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenAnIngressFilterDefers_StopsBeforeRouting()
    {
        // Arrange
        var scopes = new TrackingScopeFactory();
        var invoked = false;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var ingress = new UpdateIngress([new DelegateIngressFilter((_, _, _) => IngressOutcome.Defer)]);
        var dispatcher = CreateDispatcher(table, invoker, scopes: scopes, ingress: ingress);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.False(invoked);
        Assert.Equal(0, scopes.Created);
        Assert.Equal(DispatchResult.Deferred, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenIngressFiltersContinue_InvokesTheHandler()
    {
        // Arrange
        var invoked = false;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var ingress = new UpdateIngress([new DelegateIngressFilter((_, _, _) => IngressOutcome.Continue)]);
        var dispatcher = CreateDispatcher(table, invoker, ingress: ingress);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.True(invoked);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenIngressIsSkipped_DoesNotRunTheFilters()
    {
        // Arrange
        var invoked = false;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var filterCalls = 0;
        var ingress = new UpdateIngress([
            new DelegateIngressFilter((_, _, _) =>
            {
                filterCalls++;

                return IngressOutcome.Acknowledge;
            })
        ]);

        var dispatcher = CreateDispatcher(table, invoker, ingress: ingress);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            IngressMode.Skip,
            CancellationToken.None);

        // Assert
        Assert.True(invoked);
        Assert.Equal(0, filterCalls);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheHandlerCompletes_CompletesTheIngress()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var filter = new RecordingIngressFilter(IngressOutcome.Continue);
        var dispatcher = CreateDispatcher(table, invoker, ingress: new UpdateIngress([filter]));

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Equal(1, filter.CompleteCalls);
        Assert.Equal(0, filter.AbandonCalls);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheHandlerFails_AbandonsTheIngress()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => throw new InvalidOperationException("boom"));
        var filter = new RecordingIngressFilter(IngressOutcome.Continue);
        var dispatcher = CreateDispatcher(
            table,
            invoker,
            errorHandler: new CapturingErrorHandler(),
            ingress: new UpdateIngress([filter]));

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Failed, result);
        Assert.Equal(0, filter.CompleteCalls);
        Assert.Equal(1, filter.AbandonCalls);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheHandlerIsCanceled_AbandonsTheIngress()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => throw new OperationCanceledException());
        var filter = new RecordingIngressFilter(IngressOutcome.Continue);
        var dispatcher = CreateDispatcher(table, invoker, ingress: new UpdateIngress([filter]));

        // Act
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None).AsTask());

        // Assert
        Assert.NotNull(exception);
        Assert.Equal(0, filter.CompleteCalls);
        Assert.Equal(1, filter.AbandonCalls);
    }

    [Fact]
    public async Task DispatchAsync_WhenNoRouteMatches_CompletesTheIngress()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var filter = new RecordingIngressFilter(IngressOutcome.Continue);
        var dispatcher = CreateDispatcher(table, invoker, ingress: new UpdateIngress([filter]));

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage("/unknown"),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Equal(1, filter.CompleteCalls);
        Assert.Equal(0, filter.AbandonCalls);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheIngressAcknowledges_DoesNotCompleteTheIngress()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var filter = new RecordingIngressFilter(IngressOutcome.Acknowledge);
        var dispatcher = CreateDispatcher(table, invoker, ingress: new UpdateIngress([filter]));

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Acknowledged, result);
        Assert.Equal(0, filter.CompleteCalls);
        Assert.Equal(0, filter.AbandonCalls);
    }

    [Fact]
    public async Task DispatchAsync_WhenIngressIsSkipped_CompletesTheClaim()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var filter = new RecordingIngressFilter(IngressOutcome.Continue);
        var dispatcher = CreateDispatcher(table, invoker, ingress: new UpdateIngress([filter]));

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            IngressMode.Skip,
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.Equal(0, filter.FilterCalls);
        Assert.Equal(1, filter.CompleteCalls);
        Assert.Equal(0, filter.AbandonCalls);
    }

    [Fact]
    public void TriviumDispatcher_WhenARouteHasNoHandler_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>());

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() => CreateDispatcher(table, invoker));

        // Assert
        Assert.Contains("no handler", exception.Message);
    }

    [Fact]
    public void TriviumDispatcher_WhenNoBotIsRegistered_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() => new TriviumDispatcher(
            table,
            new Dictionary<BotId, ITelegramBotClient>(),
            invoker,
            new TrackingScopeFactory(),
            [],
            []));

        // Assert
        Assert.Contains("at least one bot", exception.Message);
    }

    [Fact]
    public void GuardResult_Deny_ReturnsTheDenial()
    {
        // Act
        var result = GuardResult.Deny("not allowed");

        // Assert
        Assert.False(result.IsAllowed);
        Assert.Equal("not allowed", result.Reason);
    }

    [Fact]
    public void GuardResult_Deny_WhenTheReasonIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => GuardResult.Deny(null!));

        // Assert
        Assert.Equal("reason", exception.ParamName);
    }

    [Fact]
    public async Task DictionaryHandlerInvoker_WhenARouteHasNoHandler_Throws()
    {
        // Arrange
        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>());

        var context = CreateContext();

        // Act
        var exception = await Assert.ThrowsAsync<TriviumInvocationException>(() =>
            invoker.InvokeAsync(new RouteId(0), context, CancellationToken.None).AsTask());

        // Assert
        Assert.Contains("no handler", exception.Message);
    }

    [Fact]
    public void DictionaryHandlerInvoker_WhenAHandlerIsNull_Throws()
    {
        // Arrange
        var handlers = new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
        {
            [new RouteId(0)] = null!
        };

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() => new DictionaryHandlerInvoker(handlers));

        // Assert
        Assert.Contains("null handler", exception.Message);
    }

    [Fact]
    public async Task DispatchAsync_RoutesACallbackQueryByItsData()
    {
        // Arrange
        var route = new CallbackQueryRoute("menu");
        var table = TriviumRouteTable.Create([route]);
        RouteMatch? matched = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            matched = ctx.Match;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery(),
            CancellationToken.None);

        // Assert
        Assert.NotNull(matched);
        Assert.Equal(RouteMatchQuality.Exact, matched.Quality);
    }

    [Fact]
    public async Task DispatchAsync_RoutesAnInlineQueryByItsText()
    {
        // Arrange
        var route = new InlineQueryRoute("search");
        var table = TriviumRouteTable.Create([route]);
        RouteMatch? matched = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            matched = ctx.Match;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateInlineQuery("search"),
            CancellationToken.None);

        // Assert
        Assert.NotNull(matched);
        Assert.Equal(RouteMatchQuality.Exact, matched.Quality);
    }

    [Fact]
    public async Task DispatchAsync_WhenOnlyTheCaptionMatches_DoesNotInvokeTheHandler()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoked = false;
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var update = UpdateBuilder.CreateMessage();
        var message = Assert.IsType<Message>(update.Message);
        message.Text = null;
        message.Caption = "/start";

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), update, CancellationToken.None);

        // Assert
        Assert.False(invoked);
    }

    [Fact]
    public async Task DispatchAsync_WhenAGuardDenies_DoesNotFallThroughToTheFallback()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var fallback = new FallbackRoute();
        var table = TriviumRouteTable.Create([route, fallback]);
        var invoked = new List<string>();
        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [route.Id] = (_, _) =>
                {
                    invoked.Add("route");

                    return ValueTask.CompletedTask;
                },
                [fallback.Id] = (_, _) =>
                {
                    invoked.Add("fallback");

                    return ValueTask.CompletedTask;
                }
            });

        var guard = new DelegateGuard(_ => GuardResult.Deny("not allowed"));
        var dispatcher = CreateDispatcher(table, invoker, guards: [guard]);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Empty(invoked);
    }

    [Fact]
    public async Task DispatchAsync_WhenAGuardDenies_DoesNotEvaluateLaterGuards()
    {
        // Arrange
        var evaluated = new List<string>();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var first = new DelegateGuard(_ =>
        {
            evaluated.Add("first");

            return GuardResult.Deny("not allowed");
        });

        var second = new DelegateGuard(_ =>
        {
            evaluated.Add("second");

            return GuardResult.Allow;
        });

        var dispatcher = CreateDispatcher(table, invoker, guards: [first, second]);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(["first"], evaluated);
    }

    [Fact]
    public async Task DispatchAsync_WhenAGuardThrows_ReportsToTheErrorHandler()
    {
        // Arrange
        var failure = new InvalidOperationException("guard");
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var guard = new DelegateGuard(_ => throw failure);
        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, guards: [guard], errorHandler: errors);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Same(failure, errors.Exception);
    }

    [Fact]
    public async Task DispatchAsync_WhenMiddlewareThrows_ReportsToTheErrorHandler()
    {
        // Arrange
        var failure = new InvalidOperationException("middleware");
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var middleware = new DelegateMiddleware((_, _) => throw failure);
        var errors = new CapturingErrorHandler();
        var dispatcher = CreateDispatcher(table, invoker, middleware: [middleware], errorHandler: errors);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Same(failure, errors.Exception);
    }

    [Fact]
    public async Task DispatchAsync_HandsTheSameTokenToTheHandler()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        var token = cts.Token;
        var contextToken = CancellationToken.None;
        var handlerToken = CancellationToken.None;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (ctx, ct) =>
        {
            contextToken = ctx.CancellationToken;
            handlerToken = ct;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), token);

        // Assert
        Assert.Equal(token, contextToken);
        Assert.Equal(token, handlerToken);
    }

    [Fact]
    public async Task DispatchAsync_StampsTheEnvelopeWithTheTimeProvider()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
        DateTimeOffset? receivedAt = null;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            receivedAt = ctx.Envelope.ReceivedAt;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker, timeProvider: new FixedTimeProvider(now));

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.NotNull(receivedAt);
        Assert.Equal(now, receivedAt.Value);
    }

    [Fact]
    public async Task DispatchAsync_StripsTheBotMentionBeforeMatching()
    {
        // Arrange
        var invocations = 0;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invocations++;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage("/start@TestBot"),
            CancellationToken.None);

        var addressed = invocations;

        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage("/start@OtherBot"),
            CancellationToken.None);

        // Assert
        Assert.Equal(1, addressed);
        Assert.Equal(1, invocations);
    }

    [Fact]
    public async Task DispatchAsync_WhenNothingMatches_DoesNotCreateAScope()
    {
        // Arrange
        var scopes = new TrackingScopeFactory();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var dispatcher = CreateDispatcher(table, invoker, scopes: scopes);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateCallbackQuery(),
            CancellationToken.None);

        // Assert
        Assert.Equal(0, scopes.Created);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheKindIsUnknownAndNoFallbackExists_DoesNotInvokeOtherHandlers()
    {
        // Arrange
        var invoked = false;
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) =>
        {
            invoked = true;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);
        var update = UpdateBuilder.CreateUnknown();

        // Act
        var result = await dispatcher.DispatchAsync(new BotId(1), update, CancellationToken.None);

        // Assert
        Assert.False(invoked);
        Assert.Equal(DispatchResult.Dispatched, result);
    }

    [Fact]
    public async Task DispatchAsync_WhenTheKindIsUnknownAndFallbackExists_UsesTheFallback()
    {
        // Arrange
        var route = new FallbackRoute();
        var table = TriviumRouteTable.Create([route]);
        TriviumContext? handled = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            handled = ctx;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(table, invoker);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateUnknown(updateId: 42),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);
        Assert.NotNull(handled);

        var match = Assert.IsType<RouteMatch>(handled.Match);

        Assert.Same(route, match.Route);
        Assert.Equal(RouteMatchQuality.Fallback, match.Quality);
        Assert.Equal(UpdateKind.Unknown, handled.Envelope.Kind);
        Assert.Equal(42, handled.Envelope.UpdateId.Value);
        Assert.Null(handled.Envelope.Actor);
        Assert.Null(handled.Envelope.Chat);
    }

    [Fact]
    public async Task DispatchAsync_DisposesScopedWorkAsynchronously()
    {
        // Arrange
        var scopes = new AsyncTrackingScopeFactory();
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var dispatcher = CreateDispatcher(table, invoker, scopes: scopes);

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.Equal(1, scopes.Created);
        Assert.Equal(1, scopes.DisposedAsync);
        Assert.Equal(0, scopes.Disposed);
    }

    [Fact]
    public async Task DispatchAsync_ExposesTheBotContextToScopedServices()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var services = new ServiceCollection();

        services.AddScoped<BotContextAccessor>();
        services.AddScoped<IBotContextAccessor>(
            provider => provider.GetRequiredService<BotContextAccessor>());

        await using var provider = services.BuildServiceProvider();
        BotInfo? captured = null;
        var invoker = CreateInvoker(route, (ctx, _) =>
        {
            var accessor = ctx.Services.GetRequiredService<IBotContextAccessor>();

            captured = accessor.BotInfo;

            return ValueTask.CompletedTask;
        });

        var dispatcher = CreateDispatcher(
            table,
            invoker,
            scopes: provider.GetRequiredService<IServiceScopeFactory>(),
            botName: "main");

        // Act
        await dispatcher.DispatchAsync(new BotId(1), UpdateBuilder.CreateMessage(), CancellationToken.None);

        // Assert
        Assert.NotNull(captured);
        Assert.Equal("main", captured.Name);
        Assert.Equal(new BotId(1), captured.Id);
    }

    [Fact]
    public void TriviumDispatcher_WhenABotHasNoClient_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);
        var bots = new Dictionary<BotId, ITelegramBotClient>
        {
            [new BotId(1)] = null!
        };

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() =>
            new TriviumDispatcher(table, bots, invoker, new TrackingScopeFactory(), [], []));

        // Assert
        Assert.Contains("has no client", exception.Message);
    }

    [Fact]
    public void TriviumDispatcher_WhenAGuardIsNull_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);

        // Act
        var exception =
            Assert.Throws<TriviumConfigurationException>(() => CreateDispatcher(table, invoker, guards: [null!]));

        // Assert
        Assert.Contains("guard cannot be null", exception.Message);
    }

    [Fact]
    public void TriviumDispatcher_WhenAMiddlewareIsNull_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var table = TriviumRouteTable.Create([route]);
        var invoker = CreateInvoker(route, (_, _) => ValueTask.CompletedTask);

        // Act
        var exception =
            Assert.Throws<TriviumConfigurationException>(() => CreateDispatcher(table, invoker, middleware: [null!]));

        // Assert
        Assert.Contains("middleware cannot be null", exception.Message);
    }

    private static TriviumDispatcher CreateDispatcher(
        TriviumRouteTable table,
        IHandlerInvoker invoker,
        IServiceScopeFactory? scopes = null,
        IReadOnlyList<IUpdateGuard>? guards = null,
        IReadOnlyList<IUpdateMiddleware>? middleware = null,
        IUpdateErrorHandler? errorHandler = null,
        TimeProvider? timeProvider = null,
        IUpdateIngress? ingress = null,
        string? botName = null,
        IReadOnlyList<string>? botUsernameAliases = null)
    {
        var bots = new Dictionary<BotId, ITelegramBotClient>
        {
            [new BotId(1)] = new FakeTelegramBotClient()
        };

        return new TriviumDispatcher(
            table,
            bots,
            invoker,
            scopes ?? new TrackingScopeFactory(),
            guards ?? [],
            middleware ?? [],
            ingress,
            errorHandler,
            botName,
            "TestBot",
            botUsernameAliases,
            timeProvider: timeProvider);
    }

    private static DictionaryHandlerInvoker CreateInvoker(
        Route route,
        Func<TriviumContext, CancellationToken, ValueTask> handler)
    {
        var handlers = new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
        {
            [route.Id] = handler
        };

        return new DictionaryHandlerInvoker(handlers);
    }

    private static TriviumContext CreateContext()
    {
        var envelope = UpdateEnvelope.Create(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            UpdateSource.InProcess,
            DateTimeOffset.UnixEpoch);

        return new TriviumContext(
            envelope,
            new FakeTelegramBotClient(),
            new EmptyServiceProvider(),
            CancellationToken.None);
    }

    private sealed class DelegateGuard(Func<TriviumContext, GuardResult> evaluate) : IUpdateGuard
    {
        public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
        {
            return ValueTask.FromResult(evaluate(ctx));
        }
    }

    private sealed class DelegateMiddleware(Func<TriviumContext, UpdatePipeline, ValueTask> invoke) : IUpdateMiddleware
    {
        public ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
        {
            return invoke(ctx, pipeline);
        }
    }

    private sealed class DelegateIngressFilter(Func<BotId, Update, CancellationToken, IngressOutcome> filter)
        : IUpdateIngressFilter
    {
        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return ValueTask.FromResult(filter(botId, update, ct));
        }
    }

    private sealed class RecordingIngressFilter(IngressOutcome outcome) : IUpdateIngressFilter
    {
        public int FilterCalls { get; private set; }
        public int CompleteCalls { get; private set; }
        public int AbandonCalls { get; private set; }

        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            FilterCalls++;

            return ValueTask.FromResult(outcome);
        }

        public ValueTask CompleteAsync(BotId botId, Update update, CancellationToken ct)
        {
            CompleteCalls++;

            return ValueTask.CompletedTask;
        }

        public ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
        {
            AbandonCalls++;

            return ValueTask.CompletedTask;
        }
    }

    private sealed class CapturingErrorHandler : IUpdateErrorHandler
    {
        public Exception? Exception { get; private set; }
        public TriviumContext? Context { get; private set; }

        public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
        {
            Exception = exception;
            Context = ctx;

            return ValueTask.CompletedTask;
        }
    }

    private sealed class TrackingScopeFactory : IServiceScopeFactory
    {
        public int Created { get; private set; }
        public int Disposed { get; private set; }

        public IServiceScope CreateScope()
        {
            Created++;

            return new TrackingScope(this);
        }

        private sealed class TrackingScope(TrackingScopeFactory owner) : IServiceScope
        {
            public IServiceProvider ServiceProvider { get; } = new EmptyServiceProvider();

            public void Dispose()
            {
                owner.Disposed++;
            }
        }
    }

    private sealed class AsyncTrackingScopeFactory : IServiceScopeFactory
    {
        public int Created { get; private set; }
        public int Disposed { get; private set; }
        public int DisposedAsync { get; private set; }

        public IServiceScope CreateScope()
        {
            Created++;

            return new AsyncTrackingScope(this);
        }

        private sealed class AsyncTrackingScope(AsyncTrackingScopeFactory owner) : IServiceScope, IAsyncDisposable
        {
            public IServiceProvider ServiceProvider { get; } = new EmptyServiceProvider();

            public void Dispose()
            {
                owner.Disposed++;
            }

            public ValueTask DisposeAsync()
            {
                owner.DisposedAsync++;

                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return now;
        }
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            return null;
        }
    }
}
