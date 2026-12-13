using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Trivium.AspNetCore.Webhooks;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.AspNetCore;

/// <summary>Registers the services the webhook endpoint needs for queued acknowledgement.</summary>
public static class TriviumWebhookServiceCollectionExtensions
{
    /// <summary>
    /// Registers the bounded enqueue queues and background dispatchers for bots using
    /// <see cref="AckMode.AfterEnqueue"/>. Call it after <c>AddTrivium</c>. The queue is in memory: updates acknowledged
    /// before processing are lost if the process crashes.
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

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Webhook ||
                bot.Webhook is not { AckMode: AckMode.AfterEnqueue } webhook)
            {
                continue;
            }

            var queue = new WebhookDispatchQueue(webhook.QueueCapacity);

            services.AddKeyedSingleton(bot.Name, queue);
            services.AddSingleton<IHostedService>(provider => new BotWebhookDispatchService(
                bot.Name,
                queue,
                provider.GetRequiredKeyedService<IUpdateDispatcher>(bot.Name),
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
