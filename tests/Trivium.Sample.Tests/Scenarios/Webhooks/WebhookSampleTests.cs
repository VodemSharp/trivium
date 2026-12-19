extern alias WebhookSample;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Testing.Fakes;

namespace Trivium.Sample.Tests.Scenarios.Webhooks;

public sealed class WebhookSampleTests
{
    private const long BotId = 100;

    [Fact]
    public async Task Post_WithValidSecret_Returns200AndDispatchesTheHandler()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        bot.Enqueue(new Message
        {
            Id = 1,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 1,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        });

        await using var factory = CreateFactory(bot: bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sent = Assert.Single(bot.Requests.OfType<SendMessageRequest>());

        Assert.Equal("pong", sent.Text);
    }

    [Fact]
    public async Task Post_WithWrongSecret_Returns403()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot: bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            TestContext.Current.CancellationToken,
            secret: "wrong-secret");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_WithoutSecret_Returns401()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot: bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            TestContext.Current.CancellationToken,
            secret: null);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_ForUnknownBot_Returns404()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot: bot);
        using var client = factory.CreateClient();

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            client,
            WebhookTestSupport.PathFor(999),
            "/ping",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_WithWrongContentType_Returns415()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot: bot);
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            WebhookTestSupport.PathFor(BotId));

        request.Content = new StringContent("{\"update_id\":1}");
        request.Headers.Add(WebhookTestSupport.SecretHeader, WebhookTestSupport.Secret);

        // Act
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_WithMalformedJson_Returns400()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);

        await using var factory = CreateFactory(bot: bot);
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            WebhookTestSupport.PathFor(BotId));

        request.Content = new StringContent("{", System.Text.Encoding.UTF8, "application/json");
        request.Headers.Add(WebhookTestSupport.SecretHeader, WebhookTestSupport.Secret);

        // Act
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_WhenIngressAcknowledges_Returns200WithoutDispatch()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        var ingress = new UpdateIngress([
            new DelegateIngressFilter((_, _, _) => IngressOutcome.Acknowledge)
        ]);

        await using var factory = CreateFactory(bot: bot, ingress: ingress);
        using var client = factory.CreateClient();

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task Post_WhenIngressDefers_Returns409WithoutDispatch()
    {
        // Arrange
        var bot = new FakeTelegramBotClient(BotId);
        var ingress = new UpdateIngress([
            new DelegateIngressFilter((_, _, _) => IngressOutcome.Defer)
        ]);

        await using var factory = CreateFactory(bot: bot, ingress: ingress);
        using var client = factory.CreateClient();

        // Act
        using var response = await WebhookTestSupport.PostAsync(
            client,
            WebhookTestSupport.PathFor(BotId),
            "/ping",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("1", response.Headers.GetValues("Retry-After").Single());
        Assert.Empty(bot.Requests);
    }

    [Fact]
    public async Task GetHealth_ReturnsHealthy()
    {
        // Arrange
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync(
            "/health",
            TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        Assert.Equal("Healthy", root.GetProperty("status").GetString());

        var checks = root.GetProperty("checks");
        Assert.True(checks.TryGetProperty("trivium-bot-registry", out var registry));
        Assert.Equal("Healthy", registry.GetProperty("status").GetString());

        var registryData = registry.GetProperty("data");
        var main = registryData.GetProperty("main");
        Assert.Equal("Webhook", main.GetProperty("transport").GetString());

        Assert.True(checks.TryGetProperty("trivium-bot-webhooks", out _));
        Assert.DoesNotContain("local-token", body, StringComparison.Ordinal);
        Assert.DoesNotContain("local-webhook-secret", body, StringComparison.Ordinal);
    }

    private static WebApplicationFactory<WebhookSample::Program> CreateFactory(
        FakeTelegramBotClient? bot = null,
        IUpdateIngress? ingress = null)
    {
        return new WebApplicationFactory<WebhookSample::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    if (bot is not null)
                    {
                        services.AddKeyedSingleton<ITelegramBotClient>("main", bot);
                    }

                    if (ingress is not null)
                    {
                        services.AddSingleton(ingress);
                    }
                });
            });
    }
}
