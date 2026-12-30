using Microsoft.Extensions.DependencyInjection;
using Trivium.AspNetCore;
using Trivium.Deduplication;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.OpenTelemetry;
using Trivium.RateLimiting;

namespace Trivium.Docs.Snippets.Hosting;

internal static class HostConfiguration
{
    public static void AddPollingBot(IServiceCollection services, string token)
    {
        services.AddTrivium<TriviumApplication>(trivium =>
        {
            trivium.AddBot("main", bot => bot
                .UsePolling()
                .WithToken(token)
                .WithUsername("my_bot")
                .WithCommandSync(CommandSyncMode.MissingOnly));
        });
    }

    public static void AddWebhookBot(IServiceCollection services, string token, string secret)
    {
        services.AddTrivium<TriviumApplication>(trivium =>
        {
            trivium.AddBot("main", bot =>
            {
                bot.UseWebhook(webhook =>
                {
                    webhook.Secret = secret;
                    webhook.AckMode = AckMode.AfterProcess;
                    webhook.ConcurrencyLimit = 4;
                    webhook.HandlerTimeout = TimeSpan.FromSeconds(10);
                });

                bot.WithToken(token);
                bot.WithUsername("my_bot");
            });
        });

        services.AddTriviumWebhook();
    }

    public static void AddResilience(IServiceCollection services)
    {
        services.AddDeduplication();
        services.AddOutboundRateLimiting();

        services.Configure<DeduplicationOptions>(options =>
        {
            options.Lease = TimeSpan.FromMinutes(5);
            options.Window = TimeSpan.FromDays(7);
            options.Capacity = 100_000;
        });

        services.Configure<OutboundRateLimitOptions>(options =>
        {
            options.AggregateLimit = 30;
            options.AggregatePeriod = TimeSpan.FromSeconds(1);
            options.PrivateChatLimit = 1;
            options.PrivateChatPeriod = TimeSpan.FromSeconds(1);
            options.GroupLimit = 20;
            options.GroupPeriod = TimeSpan.FromMinutes(1);
            options.QueueLimit = 100;
        });
    }

    public static void AddTelemetry(IServiceCollection services)
    {
        #region telemetry
        services.AddOpenTelemetry().WithTriviumInstrumentation();
        #endregion telemetry
    }
}
