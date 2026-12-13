using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Trivium.AspNetCore.Webhooks;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.AspNetCore;

/// <summary>Maps the Trivium webhook endpoint into an ASP.NET Core application.</summary>
public static class TriviumWebhookEndpointExtensions
{
    /// <summary>Maps the per-bot Telegram webhook endpoint.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">
    /// The route pattern; it must contain a <c>{botId}</c> segment that resolves to the numeric bot id.
    /// </param>
    /// <returns>The endpoint convention builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoints"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="pattern"/> is empty or does not contain a <c>{botId}</c> segment.
    /// </exception>
    public static IEndpointConventionBuilder MapTriviumWebhook(
        this IEndpointRouteBuilder endpoints,
        string pattern = "/trivium/bots/{botId}/updates")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        if (!pattern.Contains("{botId", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "The route pattern must contain a {botId} segment.",
                nameof(pattern));
        }

        ValidateQueuedDispatch(endpoints);

        return endpoints.MapPost(pattern, TriviumWebhookEndpoint.HandleAsync);
    }

    private static void ValidateQueuedDispatch(IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetService<TriviumOptions>();

        if (options is null)
        {
            return;
        }

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Webhook ||
                bot.Webhook is not { AckMode: AckMode.AfterEnqueue } ||
                endpoints.ServiceProvider.GetKeyedService<WebhookDispatchQueue>(bot.Name) is not null)
            {
                continue;
            }

            throw new TriviumConfigurationException(
                $"Bot '{bot.Name}' uses AckMode.AfterEnqueue; call AddTriviumWebhook() before mapping the endpoint.");
        }
    }
}
