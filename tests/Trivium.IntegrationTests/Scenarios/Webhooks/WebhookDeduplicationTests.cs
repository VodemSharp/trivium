using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.AspNetCore;
using Trivium.Deduplication;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;

namespace Trivium.IntegrationTests.Scenarios.Webhooks;

public sealed class WebhookDeduplicationTests
{
    private const long BotId = 500;
    private const string BotName = "dedup";

    [Fact]
    public async Task Post_WhenTheUpdateCompleted_Returns200WithoutDispatchingAgain()
    {
        // Arrange
        DeduplicationTestApplication.Reset();

        var ct = TestContext.Current.CancellationToken;

        await using var host = await StartHostAsync(ct);
        var update = UpdateBuilder.CreateMessage("/dedup", updateId: 42);

        // Act
        using var first = await PostAsync(host.Client, update, ct);
        using var second = await PostAsync(host.Client, update, ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(1, DeduplicationTestApplication.Invoked);
    }

    [Fact]
    public async Task Post_WhileTheFirstDeliveryRuns_Returns409AndCompletesOnRetry()
    {
        // Arrange
        DeduplicationTestApplication.Reset(block: true);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ct = timeout.Token;

        await using var host = await StartHostAsync(ct);
        var update = UpdateBuilder.CreateMessage("/dedup", updateId: 43);

        // Act
        var firstTask = PostAsync(host.Client, update, ct);

        await DeduplicationTestApplication.Entered.WaitAsync(ct);

        using var duplicate = await PostAsync(host.Client, update, ct);

        DeduplicationTestApplication.Release();

        using var first = await firstTask;
        using var completed = await PostAsync(host.Client, update, ct);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.Equal(1, DeduplicationTestApplication.Invoked);
    }

    [Fact]
    public async Task Post_WhenTheHandlerFails_AbandonsTheEntrySoTheRetryDispatches()
    {
        // Arrange
        DeduplicationTestApplication.Reset(failures: 1);

        var ct = TestContext.Current.CancellationToken;

        await using var host = await StartHostAsync(ct);
        var update = UpdateBuilder.CreateMessage("/dedup", updateId: 44);

        // Act
        using var first = await PostAsync(host.Client, update, ct);
        using var second = await PostAsync(host.Client, update, ct);

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(2, DeduplicationTestApplication.Invoked);
    }

    private static Task<WebhookHost> StartHostAsync(CancellationToken ct)
    {
        return WebhookHost.StartAsync(
            services =>
            {
                services.AddTrivium<DeduplicationTestApplication>(trivium => trivium.AddBot(
                    BotName,
                    bot => bot
                        .UseWebhook(options =>
                        {
                            options.Secret = WebhookTestSupport.Secret;
                            options.AckMode = AckMode.AfterProcess;
                            options.RetryAfterSeconds = 0;
                        })
                        .WithToken($"{BotId}:dedup-token")
                        .WithUsername("dedup_bot")));

                services.AddTriviumWebhook();
                services.AddDeduplication();
                services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>(
                    BotName,
                    new FakeTelegramBotClient(BotId)));
            },
            app => app.MapTriviumWebhook(),
            ct);
    }

    private static async Task<HttpResponseMessage> PostAsync(
        HttpClient client,
        Update update,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(update, JsonBotSerializerContext.Default.Update);

        using var request = new HttpRequestMessage(HttpMethod.Post, WebhookTestSupport.PathFor(BotId));
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        request.Headers.Add(WebhookTestSupport.SecretHeader, WebhookTestSupport.Secret);

        return await client.SendAsync(request, ct);
    }
}
