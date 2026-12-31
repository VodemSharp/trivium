using Microsoft.AspNetCore.Builder;
using Trivium.AspNetCore;
using Trivium.Hosting.Health;
using Trivium.RateLimiting;

namespace Trivium.Docs.Snippets.Hosting;

internal static class HostingExamples
{
    internal static void ConfigureWebhook(WebApplicationBuilder builder, WebApplication app)
    {
        #region webhook
        builder.Services.AddTriviumWebhook();
        app.MapTriviumWebhook(); // POST /trivium/bots/{botId}/updates
        #endregion webhook
    }

    internal static void ConfigureHealth(WebApplicationBuilder builder, WebApplication app)
    {
        #region health
        builder.Services.AddTriviumHealthChecks();
        app.MapTriviumHealth(); // GET /health → JSON
        #endregion health
    }

    internal static void ConfigureHealthEndpoint(WebApplicationBuilder builder, WebApplication app)
    {
        #region health-endpoint
        builder.Services.AddTriviumHealthChecks();
        app.MapTriviumHealth(); // GET /health
        #endregion health-endpoint
    }

    internal static void ConfigureRateLimiting(WebApplicationBuilder builder)
    {
        #region rate-limiting
        builder.Services.AddOutboundRateLimiting();
        #endregion rate-limiting
    }

    internal static WebApplication MapWebhookEndpoints(WebApplicationBuilder builder)
    {
        #region webhook-endpoints
        builder.Services.AddTriviumWebhook();
        builder.Services.AddTriviumHealthChecks();

        var app = builder.Build();

        app.MapTriviumWebhook();
        app.MapTriviumHealth();
        #endregion webhook-endpoints

        return app;
    }
}
