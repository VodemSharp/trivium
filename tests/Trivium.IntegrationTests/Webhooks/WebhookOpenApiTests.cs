using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Trivium.AspNetCore;
using Trivium.Hosting;

namespace Trivium.IntegrationTests.Webhooks;

public sealed class WebhookOpenApiTests
{
    private const long BotId = 300;
    private const string BotName = "host";

    [Fact]
    public async Task MapTriviumWebhook_PublishesTheWebhookOperation()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        await using var host = await WebhookHost.StartAsync(
            services =>
            {
                AddTrivium(services);
                services.AddOpenApi();
            },
            app =>
            {
                app.MapOpenApi();
                app.MapTriviumWebhook();
            },
            ct);

        // Act
        using var response = await host.Client.GetAsync("/openapi/v1.json", ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync(ct);
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;
        var paths = root.GetProperty("paths");

        // Assert
        Assert.True(paths.TryGetProperty("/trivium/bots/{botId}/updates", out var path));
        Assert.True(path.TryGetProperty("post", out var operation));

        Assert.True(operation.TryGetProperty("requestBody", out var requestBody));
        Assert.True(requestBody.TryGetProperty("content", out var content));
        Assert.True(content.TryGetProperty("application/json", out _));

        Assert.True(operation.TryGetProperty("parameters", out var parameters));
        Assert.Contains(parameters.EnumerateArray(), parameter =>
            string.Equals(parameter.GetProperty("name").GetString(), "botId", StringComparison.Ordinal) &&
            string.Equals(parameter.GetProperty("in").GetString(), "path", StringComparison.Ordinal));

        Assert.Contains(parameters.EnumerateArray(), parameter =>
            string.Equals(
                parameter.GetProperty("name").GetString(),
                "X-Telegram-Bot-Api-Secret-Token",
                StringComparison.Ordinal) &&
            string.Equals(parameter.GetProperty("in").GetString(), "header", StringComparison.Ordinal));

        Assert.True(operation.TryGetProperty("tags", out var tags));
        Assert.Contains(tags.EnumerateArray(), tag =>
            string.Equals(tag.GetString(), "Trivium", StringComparison.Ordinal));

        Assert.True(operation.TryGetProperty("responses", out var responses));
        Assert.True(responses.TryGetProperty("200", out _));
        Assert.True(responses.TryGetProperty("409", out _));
        Assert.True(responses.TryGetProperty("500", out _));
        Assert.True(responses.TryGetProperty("503", out _));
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
}
