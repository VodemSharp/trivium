using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Trivium.AspNetCore;
using Trivium.Hosting;

namespace Trivium.IntegrationTests.Harness;

/// <summary>Registers the standard host bot and authentication scheme shared by webhook host scenarios.</summary>
internal static class HostTestSupport
{
    internal const long BotId = 300;
    private const string BotName = "host";
    private const string AuthorizationPolicy = "webhook";

    internal static void AddHostBot(IServiceCollection services)
    {
        services.AddTrivium<HostTestApplication>(trivium => trivium.AddBot(
            BotName,
            bot => bot
                .UseWebhook(options => options.Secret = WebhookTestSupport.Secret)
                .WithToken($"{BotId}:host-token")
                .WithUsername("host_bot")));

        services.AddTriviumWebhook();
    }

    internal static void AddTestAuthentication(IServiceCollection services)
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
