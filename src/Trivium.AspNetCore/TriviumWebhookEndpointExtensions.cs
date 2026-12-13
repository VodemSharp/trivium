using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Trivium.AspNetCore.Webhooks;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.AspNetCore;

/// <summary>Maps the Trivium webhook endpoint into an ASP.NET Core application.</summary>
public static class TriviumWebhookEndpointExtensions
{
    private static readonly int[] _responseStatusCodes =
    [
        StatusCodes.Status200OK,
        StatusCodes.Status400BadRequest,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict,
        StatusCodes.Status413PayloadTooLarge,
        StatusCodes.Status415UnsupportedMediaType,
        StatusCodes.Status500InternalServerError,
        StatusCodes.Status503ServiceUnavailable
    ];

    /// <summary>Maps the per-bot Telegram webhook endpoint.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="pattern">
    /// The route pattern; it must contain a <c>{botId}</c> segment that resolves to the numeric bot id.
    /// </param>
    /// <returns>
    /// The endpoint convention builder, so the host can compose the endpoint with route groups, authorization
    /// policies, rate limiting and OpenAPI metadata.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="endpoints"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="pattern"/> is empty or does not contain a <c>{botId}</c> segment.
    /// </exception>
    /// <exception cref="TriviumConfigurationException">
    /// Thrown when a bot needs endpoint services (an <see cref="AckMode.AfterEnqueue"/> queue or an
    /// <see cref="AckMode.AfterProcess"/> concurrency gate) and <c>AddTriviumWebhook</c> was not called.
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

        ValidateEndpointServices(endpoints);

        var builder = endpoints
            .MapPost(pattern, TriviumWebhookEndpoint.HandleAsync)
            .WithMetadata(TriviumWebhookMetadata._instance)
            .WithTags("Trivium")
            .WithMetadata(new AcceptsMetadata(["application/json"], typeof(Update)));

        return _responseStatusCodes
            .Select(static statusCode => new ProducesResponseTypeMetadata(statusCode))
            .Aggregate(builder, static (current, metadata) => current.WithMetadata(metadata));
    }

    private static void ValidateEndpointServices(IEndpointRouteBuilder endpoints)
    {
        var options = endpoints.ServiceProvider.GetService<TriviumOptions>();

        if (options is null)
        {
            return;
        }

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Webhook || bot.Webhook is not { } webhook)
            {
                continue;
            }

            var failure = webhook.AckMode switch
            {
                AckMode.AfterEnqueue when
                    endpoints.ServiceProvider.GetKeyedService<WebhookDispatchQueue>(bot.Name) is null =>
                    $"Bot '{bot.Name}' uses AckMode.AfterEnqueue; call AddTriviumWebhook() before mapping the endpoint.",
                AckMode.AfterProcess when
                    webhook.ConcurrencyLimit > 0 &&
                    endpoints.ServiceProvider.GetKeyedService<WebhookConcurrencyGate>(bot.Name) is null =>
                    $"Bot '{bot.Name}' sets a webhook concurrency limit; " +
                    "call AddTriviumWebhook() before mapping the endpoint.",
                _ => null
            };

            if (failure is not null)
            {
                throw new TriviumConfigurationException(failure);
            }
        }
    }
}
