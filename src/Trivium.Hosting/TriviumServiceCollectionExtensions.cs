using Microsoft.Extensions.DependencyInjection;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;
using Trivium.Routing;

namespace Trivium.Hosting;

/// <summary>Registers a generated Trivium application with the service collection.</summary>
public static class TriviumServiceCollectionExtensions
{
    /// <summary>
    /// Registers the generated route table, handler invoker, controller services, bot options and the application
    /// composition. The table and invoker are built once, validated, and registered as singletons.
    /// </summary>
    /// <typeparam name="TApplication">The generated application composition.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the bots.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">
    /// Thrown when no bot is configured, a bot has no transport, a route has no handler, or a route is scoped to a bot
    /// that is not configured.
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

        services.AddSingleton(table);
        services.AddSingleton(invoker);
        services.AddSingleton(options);

        return services;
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
