using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Trivium.AspNetCore;
using Trivium.Hosting.Configuration;

namespace Trivium.Docs.Snippets.Hosting;

internal static class WebhookConfiguration
{
    public static void ConfigureRotation(BotBuilder bot)
    {
        bot.UseWebhook(options =>
        {
            options.Secret = "new-secret";
            options.PreviousSecret = "old-secret";
            options.PreviousSecretExpiresAt = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
            options.AllowedNetworks.Add(IPNetwork.Parse("149.154.160.0/20"));
        });
    }

    public static void ConfigureManagement(BotBuilder bot)
    {
        bot.UseWebhookManagement(options =>
        {
            options.Url = "https://bot.example.com/trivium/bots/100/updates";
            options.OverwriteExisting = true;
            options.DeleteOnShutdown = true;
            options.MaxConnections = 40;
        });
    }

    public static void MapWithHostFeatures(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/telegram");
        var secured = group.RequireAuthorization("telegram-webhook");

        secured.MapTriviumWebhook("/bots/{botId}/updates");
    }
}
