using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Trivium.AspNetCore;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;

namespace Trivium.IntegrationTests.Scenarios.Webhooks;

public sealed class WebhookQueueTests
{
    private const long BotId = 200;

    [Fact]
    public async Task Post_WhenTheQueueIsFull_Returns503AndDrainsAcceptedUpdates()
    {
        // Arrange
        QueueTestApplication.Reset();

        var ct = TestContext.Current.CancellationToken;
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();
        builder.Services.AddLogging();
        builder.Services.AddTrivium<QueueTestApplication>(trivium => trivium.AddBot(
            "queue",
            bot => bot
                .UseWebhook(options =>
                {
                    options.Secret = WebhookTestSupport.Secret;
                    options.AckMode = AckMode.AfterEnqueue;
                    options.QueueCapacity = 1;
                })
                .WithToken("200:queue-token")
                .WithUsername("queue_bot")));

        builder.Services.AddTriviumWebhook();

        await using var app = builder.Build();

        app.MapTriviumWebhook();

        await app.StartAsync(ct);

        try
        {
            using var client = app.GetTestClient();

            using var first = await WebhookTestSupport.PostAsync(
                client,
                WebhookTestSupport.PathFor(BotId),
                "/ping",
                ct);

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);

            await QueueTestApplication.Entered.WaitAsync(TimeSpan.FromSeconds(5), ct);

            using var second = await WebhookTestSupport.PostAsync(
                client,
                WebhookTestSupport.PathFor(BotId),
                "/ping",
                ct);

            Assert.Equal(HttpStatusCode.OK, second.StatusCode);

            using var third = await WebhookTestSupport.PostAsync(
                client,
                WebhookTestSupport.PathFor(BotId),
                "/ping",
                ct);

            // Act/Assert
            Assert.Equal(HttpStatusCode.ServiceUnavailable, third.StatusCode);
            Assert.Equal("1", third.Headers.GetValues("Retry-After").Single());

            QueueTestApplication.Release();
            await QueueTestApplication.Completed.WaitAsync(TimeSpan.FromSeconds(5), ct);

            Assert.Equal(2, QueueTestApplication.Invoked);
        }
        finally
        {
            QueueTestApplication.Release();
            await app.StopAsync(ct);
        }
    }
}
