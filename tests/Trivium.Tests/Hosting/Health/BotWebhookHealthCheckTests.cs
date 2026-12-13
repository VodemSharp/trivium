using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Testing;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting.Health;

public sealed class BotWebhookHealthCheckTests
{
    private const string Secret = "webhook-secret";
    private const string WebhookUrl = "https://example.com/trivium/bots/100/updates";

    [Fact]
    public async Task CheckHealthAsync_WhenTheWebhookIsRegistered_IsHealthy()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(WebhookUrl, pendingUpdates: 2));

        await using var provider = CreateProvider(client);
        var check = CreateCheck(provider);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);

        var data = Assert.IsType<Dictionary<string, object>>(result.Data["main"]);

        Assert.True(Assert.IsType<bool>(data["registered"]));
        Assert.Equal(2, Assert.IsType<int>(data["pendingUpdates"]));
        Assert.Equal("never", Assert.IsType<string>(data["lastErrorAt"]));
    }

    [Fact]
    public async Task CheckHealthAsync_WhenTheWebhookReportedAnError_IsDegraded()
    {
        // Arrange
        var errorAt = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(WebhookUrl, lastErrorAt: errorAt, lastError: "boom"));

        await using var provider = CreateProvider(client);
        var check = CreateCheck(provider);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);

        var data = Assert.IsType<Dictionary<string, object>>(result.Data["main"]);

        Assert.Equal("boom", Assert.IsType<string>(data["lastError"]));
        Assert.Equal(
            errorAt.ToString("O", CultureInfo.InvariantCulture),
            Assert.IsType<string>(data["lastErrorAt"]));
    }

    [Fact]
    public async Task CheckHealthAsync_WhenTheWebhookIsMissing_IsDegraded()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(string.Empty));

        await using var provider = CreateProvider(client);
        var check = CreateCheck(provider);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);

        var data = Assert.IsType<Dictionary<string, object>>(result.Data["main"]);

        Assert.False(Assert.IsType<bool>(data["registered"]));
    }

    [Fact]
    public async Task CheckHealthAsync_WhenGetWebhookInfoFails_IsUnhealthy()
    {
        // Arrange
        var handler = new ErrorHandler();
        using var httpClient = new HttpClient(handler);
        var client = new TelegramBotClient("100:secret", httpClient);

        await using var provider = CreateProvider(client);
        var check = CreateCheck(provider);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Unhealthy, result.Status);

        var data = Assert.IsType<Dictionary<string, object>>(result.Data["main"]);

        Assert.Equal("ApiRequestException 400", Assert.IsType<string>(data["error"]));
    }

    [Fact]
    public async Task CheckHealthAsync_WhenNoBotsManageTheirWebhook_IsHealthy()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);

        await using var provider = CreateProvider(client, manage: false);
        var check = CreateCheck(provider);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);
        Assert.Contains("No managed webhook bots", result.Description, StringComparison.Ordinal);
    }

    [Fact]
    public void AddTriviumHealthChecks_RegistersTheWebhookCheck()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
            "main",
            bot => bot
                .UseWebhook(options => options.Secret = Secret)
                .UseWebhookManagement(options => options.Url = WebhookUrl)
                .WithToken("100:secret")
                .WithUsername("test_bot")));

        services.AddTriviumHealthChecks();

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();

        // Act
        var registered = options.Value.Registrations.Any(
            static registration => string.Equals(registration.Name, "trivium-bot-webhooks", StringComparison.Ordinal));

        // Assert
        Assert.True(registered);
    }

    private static BotWebhookHealthCheck CreateCheck(IServiceProvider provider)
    {
        return new BotWebhookHealthCheck(
            provider.GetRequiredService<TriviumOptions>(),
            provider);
    }

    private static ServiceProvider CreateProvider(ITelegramBotClient client, bool manage = true)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
            "main",
            bot =>
            {
                bot.UseWebhook(options => options.Secret = Secret);

                if (manage)
                {
                    bot.UseWebhookManagement(options => options.Url = WebhookUrl);
                }

                bot.WithToken("100:secret");
                bot.WithUsername("test_bot");
            }));

        services.Replace(ServiceDescriptor.KeyedSingleton("main", client));

        return services.BuildServiceProvider();
    }

    private static WebhookInfo CreateInfo(
        string url,
        int pendingUpdates = 0,
        DateTime? lastErrorAt = null,
        string? lastError = null)
    {
        return new WebhookInfo
        {
            Url = url,
            PendingUpdateCount = pendingUpdates,
            LastErrorDate = lastErrorAt,
            LastErrorMessage = lastError
        };
    }

    private sealed class ErrorHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                RequestMessage = request,
                Content = new StringContent(
                    """{"ok":false,"error_code":400,"description":"Bad Request: bad webhook"}""",
                    Encoding.UTF8,
                    "application/json")
            });
        }
    }
}
