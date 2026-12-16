using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Telegram.Bot;
using Trivium.Bots;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Routing;

namespace Trivium.Testing;

/// <summary>
/// Builds a <see cref="TriviumTestHost"/>: registers services and handlers, adds guards, middleware and ingress, sets the
/// environment, then validates the dispatch invariants in <see cref="Build"/>.
/// </summary>
public sealed class TriviumTestHostBuilder
{
    private readonly TriviumRouteTable _table;
    private readonly Dictionary<Route, Func<TriviumContext, CancellationToken, ValueTask>> _handlers = [];
    private readonly List<IUpdateGuard> _guards = [];
    private readonly List<IUpdateMiddleware> _middleware = [];
    private readonly List<string> _botUsernameAliases = [];

    private Action<IServiceCollection>? _configureServices;
    private IUpdateIngress? _ingress;
    private IUpdateErrorHandler? _errorHandler;
    private string? _botUsername;
    private string? _botName;
    private TimeProvider? _timeProvider;
    private long _botId = 1;

    /// <summary>Initializes a builder for a route table.</summary>
    /// <param name="table">The table the host dispatches against.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="table"/> is <see langword="null"/>.</exception>
    public TriviumTestHostBuilder(TriviumRouteTable table)
    {
        ArgumentNullException.ThrowIfNull(table);

        _table = table;
    }

    /// <summary>Registers the services handlers resolve from the update scope.</summary>
    /// <param name="configureServices">The registration callback.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="configureServices"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder ConfigureServices(Action<IServiceCollection> configureServices)
    {
        ArgumentNullException.ThrowIfNull(configureServices);

        _configureServices = configureServices;

        return this;
    }

    /// <summary>Registers the handler for a route. A later call for the same route replaces the handler.</summary>
    /// <param name="route">The route the handler serves; the route must belong to the builder's table.</param>
    /// <param name="handler">The handler to invoke when the route matches.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="route"/> or <paramref name="handler"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder AddHandler(
        Route route,
        Func<TriviumContext, CancellationToken, ValueTask> handler)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(handler);

        _handlers[route] = handler;

        return this;
    }

    /// <summary>Adds guards, evaluated in order before the middleware pipeline.</summary>
    /// <param name="guards">The guards to add.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="guards"/> is <see langword="null"/>.</exception>
    public TriviumTestHostBuilder UseGuards(params IUpdateGuard[] guards)
    {
        ArgumentNullException.ThrowIfNull(guards);

        _guards.AddRange(guards);

        return this;
    }

    /// <summary>Adds middleware, outermost first.</summary>
    /// <param name="middleware">The middleware to add.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="middleware"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder UseMiddleware(params IUpdateMiddleware[] middleware)
    {
        ArgumentNullException.ThrowIfNull(middleware);

        _middleware.AddRange(middleware);

        return this;
    }

    /// <summary>Sets the ingress filters that run before routing.</summary>
    /// <param name="ingress">The ingress runner.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="ingress"/> is <see langword="null"/>.</exception>
    public TriviumTestHostBuilder UseIngress(IUpdateIngress ingress)
    {
        ArgumentNullException.ThrowIfNull(ingress);

        _ingress = ingress;

        return this;
    }

    /// <summary>Sets the handler for exceptions that escape a guard, middleware or handler.</summary>
    /// <param name="errorHandler">The error handler.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="errorHandler"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder UseErrorHandler(IUpdateErrorHandler errorHandler)
    {
        ArgumentNullException.ThrowIfNull(errorHandler);

        _errorHandler = errorHandler;

        return this;
    }

    /// <summary>Sets the numeric identifier of the fake bot.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <returns>This builder.</returns>
    public TriviumTestHostBuilder WithBotId(long botId)
    {
        _botId = botId;

        return this;
    }

    /// <summary>Sets the bot username used to normalize command mentions.</summary>
    /// <param name="botUsername">The username without the leading <c>@</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="botUsername"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder WithBotUsername(string botUsername)
    {
        ArgumentNullException.ThrowIfNull(botUsername);

        _botUsername = botUsername;

        return this;
    }

    /// <summary>Adds an additional bot username accepted to normalize command mentions.</summary>
    /// <param name="botUsernameAlias">The additional username without the leading <c>@</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="botUsernameAlias"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder WithBotUsernameAlias(string botUsernameAlias)
    {
        ArgumentNullException.ThrowIfNull(botUsernameAlias);

        _botUsernameAliases.Add(botUsernameAlias);

        return this;
    }

    /// <summary>Sets the bot name route scopes are matched against.</summary>
    /// <param name="botName">The bot name, as registered with <c>AddBot</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="botName"/> is <see langword="null"/>.</exception>
    public TriviumTestHostBuilder WithBotName(string botName)
    {
        ArgumentNullException.ThrowIfNull(botName);

        _botName = botName;

        return this;
    }

    /// <summary>Sets the clock used to stamp envelopes.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="timeProvider"/> is <see langword="null"/>.
    /// </exception>
    public TriviumTestHostBuilder WithTimeProvider(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        _timeProvider = timeProvider;

        return this;
    }

    /// <summary>Builds the host and validates the startup invariants.</summary>
    /// <returns>The ready host.</returns>
    /// <exception cref="TriviumConfigurationException">
    /// Thrown when a handler route does not belong to the table or a table route has no handler.
    /// </exception>
    public TriviumTestHost Build()
    {
        var tableRoutes = _table.Routes.ToHashSet();
        var stranger = _handlers.Keys.FirstOrDefault(route => !tableRoutes.Contains(route));

        if (stranger is not null)
        {
            throw new TriviumConfigurationException(
                string.Create(CultureInfo.InvariantCulture, $"Handler for {Describe(stranger)} is not in the table."));
        }

        var services = new ServiceCollection();

        services.TryAddScoped<BotContextAccessor>();
        services.TryAddScoped<IBotContextAccessor>(
            provider => provider.GetRequiredService<BotContextAccessor>());

        _configureServices?.Invoke(services);

        var provider = services.BuildServiceProvider();

        try
        {
            var botId = new BotId(_botId);
            var client = new FakeTelegramBotClient(_botId);
            var bots = new Dictionary<BotId, ITelegramBotClient>
            {
                [botId] = client
            };

            var handlers = _handlers.ToDictionary(pair => pair.Key.Id, pair => pair.Value);
            var dispatcher = new TriviumDispatcher(
                _table,
                bots,
                new DictionaryHandlerInvoker(handlers),
                provider.GetRequiredService<IServiceScopeFactory>(),
                _guards,
                _middleware,
                _ingress,
                _errorHandler,
                _botName,
                _botUsername,
                _botUsernameAliases,
                _timeProvider);

            return new TriviumTestHost(provider, dispatcher, client, botId);
        }
        catch
        {
            provider.Dispose();
            throw;
        }
    }

    private static string Describe(Route route)
    {
        return route.Name is { Length: > 0 } name ? $"route '{name}'" : $"route {route.Id.Value}";
    }
}
