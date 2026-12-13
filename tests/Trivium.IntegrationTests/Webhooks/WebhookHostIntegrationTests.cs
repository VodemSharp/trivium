using System.Net;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Trivium.AspNetCore;
using Trivium.Hosting;

namespace Trivium.IntegrationTests.Webhooks;

public sealed class WebhookHostIntegrationTests
{
    private const long BotId = 300;
    private const string BotName = "host";
    private const string AuthorizationPolicy = "webhook";
    private const string RateLimiterPolicy = "webhook";

    [Fact]
    public async Task MapTriviumWebhook_InsideARouteGroup_DispatchesTheUpdate()
    {
        // Arrange
        HostTestApplication.Reset();

        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            AddTrivium,
            app =>
            {
                var group = app.MapGroup("/telegram");
                group.MapTriviumWebhook("/bots/{botId}/updates");
            },
            ct);

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            host.Client,
            $"/telegram/bots/{BotId}/updates",
            "/ping",
            ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, HostTestApplication.Invoked);
    }

    [Fact]
    public async Task MapTriviumWebhook_WithAuthorization_Returns401WithoutCredentials()
    {
        // Arrange
        HostTestApplication.Reset();

        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            services =>
            {
                AddTrivium(services);
                AddTestAuthentication(services);
            },
            app =>
            {
                app.UseAuthentication();
                app.UseAuthorization();
                app.MapTriviumWebhook().RequireAuthorization(AuthorizationPolicy);
            },
            ct);

        // Act
        using var unauthorized = await WebhookTestSupport.PostAsync(
            host.Client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            ct);

        using var authorized = await WebhookTestSupport.PostAsync(
            host.Client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            ct,
            configureRequest: request => request.Headers.Add(TestAuthenticationHandler.Header, "1"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
        Assert.Equal(1, HostTestApplication.Invoked);
    }

    [Fact]
    public async Task MapTriviumWebhook_WithRateLimiting_Returns429WhenTheLimitIsExceeded()
    {
        // Arrange
        HostTestApplication.Reset();

        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            services =>
            {
                AddTrivium(services);
                services.AddRateLimiter(options =>
                {
                    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                    options.AddFixedWindowLimiter(RateLimiterPolicy, limiter =>
                    {
                        limiter.PermitLimit = 1;
                        limiter.Window = TimeSpan.FromHours(1);
                        limiter.QueueLimit = 0;
                    });
                });
            },
            app =>
            {
                app.UseRateLimiter();
                app.MapTriviumWebhook().RequireRateLimiting(RateLimiterPolicy);
            },
            ct);

        // Act
        using var first = await WebhookTestSupport.PostAsync(
            host.Client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            ct);

        using var second = await WebhookTestSupport.PostAsync(
            host.Client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal(1, HostTestApplication.Invoked);
    }

    [Fact]
    public async Task MapTriviumWebhook_AddsEndpointMetadata()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            AddTrivium,
            app => app.MapTriviumWebhook(),
            ct);

        var services = host.App.Services;
        var dataSource = services.GetRequiredService<EndpointDataSource>();
        var endpoints = dataSource.Endpoints;
        var routeEndpoints = endpoints.OfType<RouteEndpoint>();
        var endpoint = routeEndpoints.Single(route => string.Equals(
            route.RoutePattern.RawText,
            "/trivium/bots/{botId}/updates",
            StringComparison.Ordinal));

        // Act
        var accepts = endpoint.Metadata.GetMetadata<IAcceptsMetadata>();
        var tags = endpoint.Metadata.GetMetadata<ITagsMetadata>();
        var statusCodes = endpoint.Metadata
            .OfType<IProducesResponseTypeMetadata>()
            .Select(static metadata => metadata.StatusCode)
            .ToArray();

        // Assert
        Assert.NotNull(accepts);
        Assert.Equal(typeof(Update), accepts.RequestType);
        Assert.Contains("application/json", accepts.ContentTypes);

        Assert.NotNull(tags);
        Assert.Contains("Trivium", tags.Tags);

        Assert.Contains(StatusCodes.Status200OK, statusCodes);
        Assert.Contains(StatusCodes.Status400BadRequest, statusCodes);
        Assert.Contains(StatusCodes.Status401Unauthorized, statusCodes);
        Assert.Contains(StatusCodes.Status403Forbidden, statusCodes);
        Assert.Contains(StatusCodes.Status404NotFound, statusCodes);
        Assert.Contains(StatusCodes.Status409Conflict, statusCodes);
        Assert.Contains(StatusCodes.Status413PayloadTooLarge, statusCodes);
        Assert.Contains(StatusCodes.Status415UnsupportedMediaType, statusCodes);
        Assert.Contains(StatusCodes.Status500InternalServerError, statusCodes);
        Assert.Contains(StatusCodes.Status503ServiceUnavailable, statusCodes);
    }

    [Fact]
    public async Task MapTriviumWebhook_InAControllersHost_ServesBothTheControllerAndTheWebhook()
    {
        // Arrange
        HostTestApplication.Reset();

        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            services =>
            {
                AddTrivium(services);
                services
                    .AddControllers()
                    .ConfigureApplicationPartManager(manager =>
                    {
                        manager.ApplicationParts.Clear();
                        manager.ApplicationParts.Add(new AssemblyPart(typeof(HostPingController).Assembly));
                    });
            },
            app =>
            {
                app.MapControllers();
                app.MapTriviumWebhook();
            },
            ct);

        // Act
        using var controllerResponse = await host.Client.GetAsync("/api/hostping", ct);
        using var webhookResponse = await WebhookTestSupport.PostAsync(
            host.Client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            ct);

        var body = await controllerResponse.Content.ReadAsStringAsync(ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, controllerResponse.StatusCode);
        Assert.Contains("pong", body, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, webhookResponse.StatusCode);
        Assert.Equal(1, HostTestApplication.Invoked);
    }

    private static void AddTrivium(IServiceCollection services)
    {
        services.AddTrivium<HostTestApplication>(trivium => trivium.AddBot(
            BotName,
            bot => bot
                .UseWebhook(options => options.Secret = WebhookTestSupport.Secret)
                .WithToken($"{BotId}:host-token")
                .WithUsername("host_bot")));

        services.AddTriviumWebhook();
    }

    private static void AddTestAuthentication(IServiceCollection services)
    {
        services
            .AddAuthentication(TestAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                TestAuthenticationHandler.SchemeName,
                null);

        services.AddAuthorization(options => options.AddPolicy(
            AuthorizationPolicy,
            policy => policy.RequireAuthenticatedUser()));
    }
}
