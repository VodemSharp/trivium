using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Trivium.AspNetCore.Webhooks;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.AspNetCore;

/// <summary>Registers the services the webhook endpoint needs for queued acknowledgement and backpressure.</summary>
public static class TriviumWebhookServiceCollectionExtensions
{
    /// <summary>
    /// Registers the bounded enqueue queues and background dispatchers for bots using
    /// <see cref="AckMode.AfterEnqueue"/>, and the concurrency gates for bots using
    /// <see cref="AckMode.AfterProcess"/> with a <see cref="WebhookOptions.ConcurrencyLimit"/>. When API Explorer is
    /// configured, it also registers the webhook endpoint's OpenAPI description. Call it after <c>AddTrivium</c>. The
    /// queue is in memory: updates acknowledged before processing are lost if the process crashes.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">
    /// Thrown when <c>AddTrivium</c> has not been called first.
    /// </exception>
    public static IServiceCollection AddTriviumWebhook(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = FindOptions(services);

        services.TryAddEnumerable(
            ServiceDescriptor.Transient<IApiDescriptionProvider, TriviumWebhookApiDescriptionProvider>());

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Webhook || bot.Webhook is not { } webhook)
            {
                continue;
            }

            if (webhook.AckMode is AckMode.AfterProcess && webhook.ConcurrencyLimit > 0)
            {
                var limit = webhook.ConcurrencyLimit;

                services.AddKeyedSingleton(bot.Name, (_, _) => new WebhookConcurrencyGate(limit));
            }

            if (webhook.AckMode is not AckMode.AfterEnqueue)
            {
                continue;
            }

            var queue = new WebhookDispatchQueue(webhook.QueueCapacity, bot.Name);

            services.AddKeyedSingleton(bot.Name, queue);
            services.AddSingleton<IHostedService>(provider => new BotWebhookDispatchService(
                bot.Name,
                queue,
                provider.GetRequiredKeyedService<IUpdateDispatcher>(bot.Name),
                webhook.HandlerTimeout,
                provider.GetService<TimeProvider>() ?? TimeProvider.System,
                provider.GetRequiredService<ILogger<BotWebhookDispatchService>>()));
        }

        return services;
    }

    private static TriviumOptions FindOptions(IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == typeof(TriviumOptions) &&
                descriptor.ImplementationInstance is TriviumOptions options)
            {
                return options;
            }
        }

        throw new TriviumConfigurationException("AddTriviumWebhook must be called after AddTrivium.");
    }
}
