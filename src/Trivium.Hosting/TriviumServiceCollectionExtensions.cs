using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;
using Trivium.Bots;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Commands;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Hosting.Logging;
using Trivium.Hosting.Polling;
using Trivium.Hosting.RateLimiting;
using Trivium.Hosting.Telemetry;
using Trivium.Hosting.Webhooks;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Hosting;

/// <summary>Registers a generated Trivium application with the service collection.</summary>
public static class TriviumServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the generated route table, handler invoker, controller services, bot options, bot registry, one keyed
        /// <see cref="ITelegramBotClient"/> and one keyed <see cref="IUpdateDispatcher"/> per enabled bot. The table, invoker
        /// and dispatchers are built once and registered as singletons. At host startup, every enabled bot without an
        /// explicit <c>WithUsername(...)</c> resolves its username with <c>GetMe</c> before the transports start; command
        /// synchronization, when enabled, and webhook management, when configured, then run before the transports start;
        /// polling bots receive updates through their per-bot hosted service.
        /// </summary>
        /// <typeparam name="TApplication">The generated application composition.</typeparam>
        /// <param name="configure">Configures the bots.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
        /// <exception cref="TriviumConfigurationException">
        /// Thrown when no bot is configured, a bot has no transport, an enabled bot has no token, a token is malformed, two
        /// bots share an id, a route has no handler, or a route is scoped to a bot that is not configured.
        /// </exception>
        public IServiceCollection AddTrivium<TApplication>(
            Action<TriviumBuilder> configure)
            where TApplication : ITriviumApplication
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            var builder = new TriviumBuilder();

            configure(builder);

            return AddTriviumCore<TApplication>(services, builder);
        }

        /// <summary>
        /// Registers the generated route table, handler invoker, controller services, bot options, bot registry, one keyed
        /// <see cref="ITelegramBotClient"/> and one keyed <see cref="IUpdateDispatcher"/> per enabled bot, resolving bot
        /// configuration from a service provider. The provider contains the services registered so far, so options
        /// configured with <c>Configure</c> or configuration binding are available inside <paramref name="configure"/>.
        /// </summary>
        /// <typeparam name="TApplication">The generated application composition.</typeparam>
        /// <param name="configure">Configures the bots from the resolved services.</param>
        /// <returns>The service collection.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
        /// <exception cref="TriviumConfigurationException">
        /// Thrown when no bot is configured, a bot has no transport, an enabled bot has no token, a token is malformed, two
        /// bots share an id, a route has no handler, or a route is scoped to a bot that is not configured.
        /// </exception>
        public IServiceCollection AddTrivium<TApplication>(
            Action<TriviumBuilder, IServiceProvider> configure)
            where TApplication : ITriviumApplication
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configure);

            var builder = new TriviumBuilder();

            using (var providers = services.BuildServiceProvider())
            {
                configure(builder, providers);
            }

            return AddTriviumCore<TApplication>(services, builder);
        }
    }

    private static IServiceCollection AddTriviumCore<TApplication>(
        IServiceCollection services,
        TriviumBuilder builder)
        where TApplication : ITriviumApplication
    {
        var options = builder.Build();
        var table = TApplication.CreateRouteTable();
        var invoker = TApplication.CreateHandlerInvoker();

        Validate(table, invoker, options);

        TApplication.RegisterServices(services);

        services.AddSingleton(table);
        services.AddSingleton(invoker);
        services.AddSingleton(options);

        var registry = RegisterBots(services, options);

        services.TryAddSingleton<IUpdateErrorHandler, LoggingUpdateErrorHandler>();
        services.TryAddSingleton<BotHealthTracker>();
        services.TryAddScoped<BotContextAccessor>();
        services.TryAddScoped<IBotContextAccessor>(
            provider => provider.GetRequiredService<BotContextAccessor>());

        RegisterDispatchers(services, options, registry);

        services.AddSingleton<IHostedService>(provider => new StartupBannerService(
            provider.GetRequiredService<IBotRegistry>(),
            provider.GetRequiredService<TriviumRouteTable>(),
            provider.GetRequiredService<ILogger<StartupBannerService>>()));

        services.AddSingleton<IHostedService>(provider => new BotIdentityService(
            provider.GetRequiredService<IBotRegistry>(),
            provider,
            provider.GetRequiredService<ILogger<BotIdentityService>>()));

        RegisterCommandSync<TApplication>(services, options);
        RegisterWebhookManagement<TApplication>(services, options);
        RegisterPolling<TApplication>(services, options);
        RegisterLifecycle(services, options);

        return services;
    }

    private static void RegisterCommandSync<TApplication>(IServiceCollection services, TriviumOptions options)
        where TApplication : ITriviumApplication
    {
        var enabled = options.Bots.Any(static bot =>
            bot.CommandSync.Mode is not CommandSyncMode.None &&
            bot.Transport is not BotTransport.None &&
            bot.BotId is not null);

        if (!enabled)
        {
            return;
        }

        services.AddSingleton<IHostedService>(provider => new BotCommandSyncService(
            options,
            TApplication.GetCommandManifest,
            provider,
            provider.GetRequiredService<ILogger<BotCommandSyncService>>()));
    }

    private static void RegisterWebhookManagement<TApplication>(IServiceCollection services, TriviumOptions options)
        where TApplication : ITriviumApplication
    {
        var enabled = options.Bots.Any(static bot =>
            bot.Transport is BotTransport.Webhook &&
            bot.BotId is not null &&
            bot.WebhookManagement is not null);

        if (!enabled)
        {
            return;
        }

        services.AddSingleton<IHostedService>(provider => new BotWebhookManagementService(
            options,
            TApplication.GetAllowedUpdates,
            provider,
            provider.GetService<IHostEnvironment>(),
            provider.GetRequiredService<ILogger<BotWebhookManagementService>>()));
    }

    private static void RegisterPolling<TApplication>(IServiceCollection services, TriviumOptions options)
        where TApplication : ITriviumApplication
    {
        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Polling || bot.BotId is not { } botId)
            {
                continue;
            }

            var allowedUpdates = TApplication.GetAllowedUpdates(bot.Name);

            services.AddKeyedSingleton<BotPollingService>(
                bot.Name,
                (provider, _) => CreatePollingService(provider, bot, botId, allowedUpdates));

            services.AddSingleton<IHostedService>(
                provider => provider.GetRequiredKeyedService<BotPollingService>(bot.Name));
        }
    }

    private static BotPollingService CreatePollingService(
        IServiceProvider provider,
        BotOptions bot,
        BotId botId,
        IReadOnlyList<UpdateType> allowedUpdates)
    {
        var hostOptions = provider.GetService<IOptions<HostOptions>>();
        var shutdownTimeout = hostOptions?.Value.ShutdownTimeout ?? TimeSpan.FromSeconds(30);

        return new BotPollingService(
            bot.Name,
            botId,
            provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name),
            provider,
            allowedUpdates,
            provider.GetRequiredService<BotHealthTracker>(),
            shutdownTimeout,
            provider.GetService<IHostApplicationLifetime>(),
            provider.GetRequiredService<ILogger<BotPollingService>>(),
            provider.GetService<TimeProvider>() ?? TimeProvider.System);
    }

    private static void RegisterLifecycle(IServiceCollection services, TriviumOptions options)
    {
        var pollingBots = options.Bots
            .Where(static bot => bot.Transport is BotTransport.Polling && bot.BotId is not null)
            .Select(static bot => bot.Name)
            .ToArray();

        services.TryAddSingleton<IBotLifecycle>(
            provider => new BotLifecycle(provider, pollingBots));
    }

    private static BotRegistry RegisterBots(IServiceCollection services, TriviumOptions options)
    {
        var descriptors = new BotDescriptor[options.Bots.Count];

        for (var index = 0; index < options.Bots.Count; index++)
        {
            descriptors[index] = new BotDescriptor(options.Bots[index]);
        }

        var registry = new BotRegistry(descriptors);

        services.AddSingleton<IBotRegistry>(registry);

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is BotTransport.None || bot.Token is not { } token)
            {
                continue;
            }

            services.AddKeyedSingleton<ITelegramBotClient>(
                bot.Name,
                (provider, _) => CreateTelegramBotClient(provider, bot, token));
        }

        return registry;
    }

    private static ITelegramBotClient CreateTelegramBotClient(
        IServiceProvider provider,
        BotOptions bot,
        string token)
    {
        var thresholdSeconds = (int)Math.Ceiling(bot.TooManyRequestsRetryThreshold.TotalSeconds);
        var clientOptions = new TelegramBotClientOptions(
            token,
            baseUrl: null,
            useTestEnvironment: bot.UseTestEnvironment)
        {
            RetryCount = bot.TooManyRequestsRetryCount,
            RetryThreshold = thresholdSeconds
        };

        var client = new TelegramBotClient(clientOptions);
        var botId = bot.BotId ?? throw new TriviumConfigurationException($"Bot '{bot.Name}' has no bot id.");
        ITelegramBotClient decorated = new InstrumentedTelegramBotClient(client, botId.Value, bot.Name);

        if (provider.GetService<IOutboundRateLimiter>() is { } rateLimiter)
        {
            decorated = new RateLimitedTelegramBotClient(decorated, rateLimiter, botId);
        }

        return decorated;
    }

    private static void RegisterDispatchers(
        IServiceCollection services,
        TriviumOptions options,
        BotRegistry registry)
    {
        foreach (var bot in options.Bots)
        {
            if (bot.Transport is BotTransport.None || bot.BotId is null)
            {
                continue;
            }

            if (!registry.TryFindByName(bot.Name, out var descriptor))
            {
                throw new TriviumConfigurationException(
                    $"Bot '{bot.Name}' is missing from the bot registry.");
            }

            services.AddKeyedSingleton<IUpdateDispatcher>(
                bot.Name,
                (provider, _) => CreateDispatcher(provider, options, descriptor));
        }
    }

    private static LoggingUpdateDispatcher CreateDispatcher(
        IServiceProvider provider,
        TriviumOptions options,
        BotDescriptor bot)
    {
        var clients = new Dictionary<BotId, ITelegramBotClient>();

        foreach (var candidate in options.Bots)
        {
            if (candidate.Transport is BotTransport.None || candidate.BotId is not { } botId)
            {
                continue;
            }

            clients.Add(botId, provider.GetRequiredKeyedService<ITelegramBotClient>(candidate.Name));
        }

        var guards = provider.GetServices<IUpdateGuard>().ToArray();
        var applicationMiddleware = provider.GetServices<IUpdateMiddleware>().ToArray();
        var middleware = new IUpdateMiddleware[applicationMiddleware.Length + 1];

        middleware[0] = new UpdateLogScopeMiddleware(
            provider.GetRequiredService<ILogger<UpdateLogScopeMiddleware>>());

        applicationMiddleware.CopyTo(middleware, 1);

        var ingress = provider.GetService<IUpdateIngress>();
        var errorHandler = provider.GetService<IUpdateErrorHandler>();
        var timeProvider = provider.GetService<TimeProvider>() ?? TimeProvider.System;
        var dispatcher = new TriviumDispatcher(
            provider.GetRequiredService<TriviumRouteTable>(),
            clients,
            provider.GetRequiredService<IHandlerInvoker>(),
            provider.GetRequiredService<IServiceScopeFactory>(),
            guards,
            middleware,
            ingress,
            errorHandler,
            botName: bot.Name,
            botUsername: bot.Username,
            timeProvider: timeProvider,
            source: MapSource(bot.Transport));

        var logger = provider.GetRequiredService<ILogger<LoggingUpdateDispatcher>>();

        return new LoggingUpdateDispatcher(dispatcher, bot.Name, logger);
    }

    private static UpdateSource MapSource(BotTransport transport)
    {
        return transport switch
        {
            BotTransport.Polling => UpdateSource.Polling,
            BotTransport.Webhook => UpdateSource.Webhook,
            _ => UpdateSource.InProcess
        };
    }

    private static void Validate(TriviumRouteTable table, IHandlerInvoker invoker, TriviumOptions options)
    {
        foreach (var route in table.Routes)
        {
            if (!invoker.CanInvoke(route.Id))
            {
                throw new TriviumConfigurationException(
                    $"Route {route.Id.Value} has no handler.");
            }

            foreach (var botName in route.Bots)
            {
                var configured = options.Bots.Any(bot => string.Equals(bot.Name, botName, StringComparison.Ordinal));

                if (!configured)
                {
                    throw new TriviumConfigurationException(
                        $"Route {route.Id.Value} is scoped to bot '{botName}', which is not configured.");
                }
            }
        }
    }
}
