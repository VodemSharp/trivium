using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Bots;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Telemetry;
using Trivium.Updates;

namespace Trivium.Dispatch;

/// <summary>
/// The M1 dispatch pipeline: ingress filters, one scope per dispatched update, one matched route, guards before
/// middleware, and a strongly typed invoker at the end. Exceptions that escape a guard, middleware or handler are
/// reported to the configured handler and produce <see cref="DispatchResult.Failed"/>; filter, envelope and matching
/// failures escape. A callback payload that cannot be decoded invokes the table's fallback route when one exists,
/// instead of the error handler. Cancellation is never reported as an error. An ingress claim is completed after a
/// successful dispatch and abandoned on failure or cancellation.
/// </summary>
public sealed class TriviumDispatcher : IUpdateDispatcher
{
    private readonly Dictionary<BotId, ITelegramBotClient> _bots;
    private readonly RouteMatcher _matcher;
    private readonly FallbackRoute? _fallback;
    private readonly IHandlerInvoker _invoker;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IUpdateGuard[] _guards;
    private readonly IUpdateIngress _ingress;
    private readonly IUpdateErrorHandler? _errorHandler;
    private readonly TimeProvider _timeProvider;
    private readonly UpdateSource _source;
    private readonly UpdatePipeline _pipeline;
    private readonly string? _botName;
    private readonly string? _botUsername;
    private readonly string[] _botUsernameAliases;

    /// <summary>Initializes the dispatcher and validates the startup invariants.</summary>
    /// <param name="table">The route table to match against.</param>
    /// <param name="bots">The clients of the bots this dispatcher serves, keyed by bot identifier.</param>
    /// <param name="invoker">The handler invoker keyed by route identifier.</param>
    /// <param name="scopeFactory">Creates the scope that lives for one update.</param>
    /// <param name="guards">The guards evaluated before the middleware pipeline, in order.</param>
    /// <param name="middleware">The middleware wrapping the handler, outermost first.</param>
    /// <param name="ingress">
    /// The ingress filters that run before routing, or <see langword="null"/> to run none.
    /// </param>
    /// <param name="errorHandler">The handler for escaped exceptions, or <see langword="null"/> to rethrow them.</param>
    /// <param name="botName">
    /// The bot name route scopes are matched against, or <see langword="null"/> when the caller has none. The M3
    /// registry supplies it per bot.
    /// </param>
    /// <param name="botUsername">
    /// This bot's canonical username without the leading <c>@</c>, used to normalize <c>/command@bot</c>.
    /// </param>
    /// <param name="botUsernameAliases">
    /// Additional usernames accepted for <c>/command@username</c> normalization, such as the previous username during a
    /// rename, or <see langword="null"/> when there are none.
    /// </param>
    /// <param name="timeProvider">The clock used to stamp the envelope; defaults to <see cref="TimeProvider.System"/>.</param>
    /// <param name="source">The transport that delivers updates to this dispatcher; defaults to <see cref="UpdateSource.InProcess"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">
    /// Thrown when no bot is registered, a bot has no client, a route has no handler, or a guard or middleware is
    /// <see langword="null"/>.
    /// </exception>
    public TriviumDispatcher(
        TriviumRouteTable table,
        IReadOnlyDictionary<BotId, ITelegramBotClient> bots,
        IHandlerInvoker invoker,
        IServiceScopeFactory scopeFactory,
        IReadOnlyList<IUpdateGuard> guards,
        IReadOnlyList<IUpdateMiddleware> middleware,
        IUpdateIngress? ingress = null,
        IUpdateErrorHandler? errorHandler = null,
        string? botName = null,
        string? botUsername = null,
        IReadOnlyList<string>? botUsernameAliases = null,
        TimeProvider? timeProvider = null,
        UpdateSource source = UpdateSource.InProcess)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(bots);
        ArgumentNullException.ThrowIfNull(invoker);
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(guards);
        ArgumentNullException.ThrowIfNull(middleware);

        if (guards.Contains(null!))
        {
            throw new TriviumConfigurationException("A guard cannot be null.");
        }

        if (middleware.Contains(null!))
        {
            throw new TriviumConfigurationException("A middleware cannot be null.");
        }

        if (bots.Count == 0)
        {
            throw new TriviumConfigurationException("A dispatcher needs at least one bot.");
        }

        foreach (var pair in bots)
        {
            if (pair.Value is null)
            {
                throw new TriviumConfigurationException(
                    string.Create(CultureInfo.InvariantCulture, $"Bot {pair.Key.Value} has no client."));
            }
        }

        foreach (var route in table.Routes)
        {
            if (!invoker.CanInvoke(route.Id))
            {
                throw new TriviumConfigurationException(
                    string.Create(CultureInfo.InvariantCulture, $"Route {route.Id.Value} has no handler."));
            }
        }

        _bots = bots.ToDictionary(pair => pair.Key, pair => pair.Value);
        _botName = botName;
        _botUsername = botUsername;
        _botUsernameAliases = botUsernameAliases is null ? [] : [.. botUsernameAliases];
        _matcher = new RouteMatcher(table, botName, botUsername, _botUsernameAliases);
        _fallback = table.FindFallback(botName);
        _invoker = invoker;
        _scopeFactory = scopeFactory;
        _guards = [.. guards];
        _ingress = ingress ?? UpdateIngress.Empty;
        _errorHandler = errorHandler;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _source = source;
        _pipeline = BuildPipeline(middleware);
    }

    /// <inheritdoc />
    public ValueTask<DispatchResult> DispatchAsync(BotId botId, Update update, CancellationToken ct)
    {
        return DispatchAsync(botId, update, IngressMode.Run, ct);
    }

    /// <inheritdoc />
    public async ValueTask<DispatchResult> DispatchAsync(
        BotId botId,
        Update update,
        IngressMode ingressMode,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (!_bots.TryGetValue(botId, out var bot))
        {
            throw new TriviumConfigurationException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Bot {botId.Value} is not registered with this dispatcher."));
        }

        var kind = update.Type.ToUpdateKind();
        using var activity = TriviumTelemetry.StartUpdateActivity(
            botId,
            _botName,
            new UpdateId(update.Id),
            kind,
            _source);

        var started = Stopwatch.GetTimestamp();
        var outcome = UpdateOutcome.Error;

        TriviumTelemetry.RecordUpdateReceived(botId, kind, _source);

        try
        {
            var result = await DispatchWithIngressAsync(botId, bot, update, ingressMode, ct);
            outcome = MapOutcome(result);

            return result;
        }
        catch (OperationCanceledException)
        {
            outcome = UpdateOutcome.Cancelled;
            throw;
        }
        catch (Exception)
        {
            outcome = UpdateOutcome.Error;
            throw;
        }
        finally
        {
            TriviumTelemetry.CompleteUpdateActivity(activity, outcome);
            TriviumTelemetry.RecordUpdateCompleted(
                botId,
                kind,
                _source,
                outcome,
                Stopwatch.GetElapsedTime(started));
        }
    }

    private static UpdateOutcome MapOutcome(DispatchResult result)
    {
        return result switch
        {
            DispatchResult.Dispatched => UpdateOutcome.Dispatched,
            DispatchResult.Acknowledged => UpdateOutcome.Acknowledged,
            DispatchResult.Deferred => UpdateOutcome.Deferred,
            DispatchResult.Failed => UpdateOutcome.Failed,
            _ => UpdateOutcome.Error
        };
    }

    private async ValueTask<DispatchResult> DispatchWithIngressAsync(
        BotId botId,
        ITelegramBotClient bot,
        Update update,
        IngressMode ingressMode,
        CancellationToken ct)
    {
        var claimed = ingressMode is IngressMode.Skip;

        if (ingressMode is IngressMode.Run)
        {
            var outcome = await _ingress.RunAsync(botId, update, ct);

            if (outcome != IngressOutcome.Continue)
            {
                return outcome == IngressOutcome.Acknowledge
                    ? DispatchResult.Acknowledged
                    : DispatchResult.Deferred;
            }

            claimed = true;
        }

        try
        {
            var result = await DispatchUpdateAsync(botId, bot, update, ct);

            if (!claimed)
            {
                return result;
            }

            if (result is DispatchResult.Failed)
            {
                await _ingress.AbandonAsync(botId, update, CancellationToken.None);
            }
            else
            {
                await _ingress.CompleteAsync(botId, update, CancellationToken.None);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            if (claimed)
            {
                await _ingress.AbandonAsync(botId, update, CancellationToken.None);
            }

            throw;
        }
        catch (Exception)
        {
            if (claimed)
            {
                await _ingress.AbandonAsync(botId, update, CancellationToken.None);
            }

            throw;
        }
    }

    private async ValueTask<DispatchResult> DispatchUpdateAsync(
        BotId botId,
        ITelegramBotClient bot,
        Update update,
        CancellationToken ct)
    {
        var envelope = UpdateEnvelope.Create(botId, update, _source, _timeProvider.GetUtcNow());
        var text = UpdateResolver.ResolveText(update, envelope.Kind);
        var match = _matcher.Match(envelope.Kind, text);

        if (match is null)
        {
            return DispatchResult.Dispatched;
        }

        TriviumTelemetry.SetUpdateRoute(Activity.Current, match.Route);

        await using var scope = _scopeFactory.CreateAsyncScope();
        var botInfo = new BotInfo(_botName, botId, _botUsername, _botUsernameAliases);

        if (scope.ServiceProvider.GetService<BotContextAccessor>() is { } botContext)
        {
            botContext.BotInfo = botInfo;
        }

        var context = new TriviumContext(envelope, bot, scope.ServiceProvider, ct, match, botInfo);

        try
        {
            var globalAllowed = await EvaluateGuardsAsync(context, _guards, ct);

            if (!globalAllowed)
            {
                return DispatchResult.Dispatched;
            }

            var routeAllowed = await EvaluateGuardsAsync(context, match.Route.Guards, ct);

            if (!routeAllowed)
            {
                return DispatchResult.Dispatched;
            }

            await _pipeline(context);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (CallbackDataDecodeException) when (_fallback is not null)
        {
            var fallbackContext = CreateFallbackContext(context, _fallback);

            TriviumTelemetry.SetUpdateRoute(Activity.Current, _fallback);

            try
            {
                await InvokeHandlerAsync(_fallback.Id, fallbackContext, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception fallbackException)
            {
                if (_errorHandler is null)
                {
                    throw;
                }

                await _errorHandler.HandleAsync(fallbackContext, fallbackException, ct);

                return DispatchResult.Failed;
            }
        }
        catch (Exception exception)
        {
            if (_errorHandler is null)
            {
                throw;
            }

            await _errorHandler.HandleAsync(context, exception, ct);

            return DispatchResult.Failed;
        }

        return DispatchResult.Dispatched;
    }

    private static TriviumContext CreateFallbackContext(TriviumContext context, FallbackRoute fallback)
    {
        var match = new RouteMatch(
            fallback,
            CommandArguments.Empty,
            RouteParameters.Empty,
            RouteMatchQuality.Fallback);

        var fallbackContext = new TriviumContext(
            context.Envelope,
            context.Bot,
            context.Services,
            context.CancellationToken,
            match,
            context.BotInfo);

        foreach (var pair in context.Items)
        {
            fallbackContext.Items[pair.Key] = pair.Value;
        }

        return fallbackContext;
    }

    private static async ValueTask<bool> EvaluateGuardsAsync(
        TriviumContext context,
        IReadOnlyList<IUpdateGuard> guards,
        CancellationToken ct)
    {
        foreach (var guard in guards)
        {
            var result = await guard.EvaluateAsync(context, ct);

            if (!result.IsAllowed)
            {
                return false;
            }
        }

        return true;
    }

    private UpdatePipeline BuildPipeline(IReadOnlyList<IUpdateMiddleware> middleware)
    {
        UpdatePipeline pipeline = InvokeTerminalAsync;

        for (var index = middleware.Count - 1; index >= 0; index--)
        {
            var current = middleware[index];
            var next = pipeline;
            pipeline = ctx => current.InvokeAsync(ctx, next);
        }

        return pipeline;
    }

    private ValueTask InvokeTerminalAsync(TriviumContext ctx)
    {
        var match = ctx.Match
            ?? throw new TriviumInvocationException("The terminal step ran without a matched route.");

        return InvokeHandlerAsync(match.Route.Id, ctx, ctx.CancellationToken);
    }

    private async ValueTask InvokeHandlerAsync(RouteId routeId, TriviumContext ctx, CancellationToken ct)
    {
        var route = ctx.Match?.Route
            ?? throw new TriviumInvocationException("The handler ran without a matched route.");

        using var activity = TriviumTelemetry.StartHandlerActivity(ctx, route);
        var started = Stopwatch.GetTimestamp();

        try
        {
            await _invoker.InvokeAsync(routeId, ctx, ct);
        }
        catch (Exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error);

            throw;
        }
        finally
        {
            TriviumTelemetry.RecordHandlerDuration(ctx, route, Stopwatch.GetElapsedTime(started));
        }
    }
}
