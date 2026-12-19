using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.AspNetCore;
using Trivium.Hosting;
using Trivium.Hosting.Health;
using Trivium.Testing.Fakes;

namespace Trivium.IntegrationTests.Scenarios.Webhooks;

public sealed class WebhookHealthTests
{
    private const long BotId = 300;
    private const string BotName = "health";
    private const string WebhookUrl = "https://example.test/trivium/bots/300/updates";

    [Fact]
    public async Task GetHealth_WithAManagedWebhook_IncludesPerBotWebhookStatus()
    {
        // Arrange
        var client = new FakeTelegramBotClient(BotId);
        client.Enqueue(new WebhookInfo
        {
            Url = WebhookUrl,
            PendingUpdateCount = 2
        });

        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            services =>
            {
                services.AddTrivium<HostTestApplication>(trivium => trivium.AddBot(
                    BotName,
                    bot => bot
                        .UseWebhook(options => options.Secret = WebhookTestSupport.Secret)
                        .UseWebhookManagement(options => options.Url = WebhookUrl)
                        .WithToken($"{BotId}:host-token")
                        .WithUsername("health_bot")));

                services.AddKeyedSingleton<ITelegramBotClient>(BotName, client);
                services.AddTriviumHealthChecks();
            },
            app => app.MapTriviumHealth(),
            ct);

        // Act
        using var response = await host.Client.GetAsync("/health", ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync(ct);
        using var document = JsonDocument.Parse(body);
        var checks = document.RootElement.GetProperty("checks");
        var webhooks = checks.GetProperty("trivium-bot-webhooks");
        var data = webhooks.GetProperty("data");
        var bot = data.GetProperty(BotName);

        // Assert
        Assert.Equal("Healthy", webhooks.GetProperty("status").GetString());
        Assert.True(bot.GetProperty("registered").GetBoolean());
        Assert.Equal(2, bot.GetProperty("pendingUpdates").GetInt32());
        Assert.Equal("default", bot.GetProperty("maxConnections").GetString());
        Assert.Equal("never", bot.GetProperty("lastErrorAt").GetString());
    }
}
