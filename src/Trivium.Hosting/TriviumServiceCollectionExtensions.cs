using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Routing;

namespace Trivium.Hosting;

/// <summary>Registers a generated Trivium application with the service collection.</summary>
public static class TriviumServiceCollectionExtensions
{
    /// <summary>
    /// Registers the generated route table, handler invoker, controller services, bot options, bot registry and one keyed
    /// <see cref="ITelegramBotClient"/> per enabled bot. The table and invoker are built once, validated, and registered
    /// as singletons.
    /// </summary>
    /// <typeparam name="TApplication">The generated application composition.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the bots.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">
    /// Thrown when no bot is configured, a bot has no transport, an enabled bot has no token, a token is malformed, two
    /// bots share an id, a route has no handler, or a route is scoped to a bot that is not configured.
    /// </exception>
    public static IServiceCollection AddTrivium<TApplication>(
        this IServiceCollection services,
        Action<TriviumBuilder> configure)
        where TApplication : ITriviumApplication
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new TriviumBuilder();

        configure(builder);

        var options = builder.Build();
        var table = TApplication.CreateRouteTable();
        var invoker = TApplication.CreateHandlerInvoker();

        Validate(table, invoker, options);

        TApplication.RegisterServices(services);

        RegisterBots(services, options);

        services.AddSingleton(table);
        services.AddSingleton(invoker);
        services.AddSingleton(options);

        return services;
    }

    private static void RegisterBots(IServiceCollection services, TriviumOptions options)
    {
        var descriptors = new BotDescriptor[options.Bots.Count];

        for (var index = 0; index < options.Bots.Count; index++)
        {
            descriptors[index] = new BotDescriptor(options.Bots[index]);
        }

        services.AddSingleton<IBotRegistry>(new BotRegistry(descriptors));

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is BotTransport.None || bot.Token is not { } token)
            {
                continue;
            }

            services.AddKeyedSingleton<ITelegramBotClient>(
                bot.Name,
                (_, _) => new TelegramBotClient(token));
        }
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
                var configured = options.Bots.Any(
                    bot => string.Equals(bot.Name, botName, StringComparison.Ordinal));

                if (!configured)
                {
                    throw new TriviumConfigurationException(
                        $"Route {route.Id.Value} is scoped to bot '{botName}', which is not configured.");
                }
            }
        }
    }
}
