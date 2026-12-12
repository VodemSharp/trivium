using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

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

        return endpoints.MapPost(pattern, TriviumWebhookEndpoint.HandleAsync);
    }
}
