using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.AspNetCore;
using Trivium.Hosting;
using Trivium.Hosting.Telemetry;
using Trivium.Testing;
using Trivium.Tests.Hosting.TestApplications;
using Trivium.Tests.Infrastructure;

namespace Trivium.Tests.Webhooks;

public sealed class WebhookTelemetryTests
{
    private const string Secret = "webhook-super-secret";
    private const long BotId = 918001;
    private const string Token = "918001:super-secret-bot-token";
    private const string SensitiveText =
        "secret-callback-payload file-secret-url +15551234567";

    [Fact]
    public async Task HandleAsync_WithAValidUpdate_TracesEndToEndByUpdateId()
    {
        // Arrange
        TracedApplication.Reset();
        using var activities = new ActivityCollector();
        var fake = new FakeTelegramBotClient(BotId);
        fake.Enqueue(CreateMessage());
        await using var provider = CreateProvider(fake);
        var context = CreateContext(provider, CreateUpdateJson("/trace"));

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(1, TracedApplication.InvokedCount);

        var updateActivity = GetSingleActivity(activities, "trivium.update.dispatch");

        Assert.Equal("Webhook", updateActivity.GetTagItem("trivium.transport"));
        Assert.Equal(1, updateActivity.GetTagItem("trivium.update_id"));
        Assert.Equal("Message", updateActivity.GetTagItem("trivium.update_kind"));
        Assert.Equal("TracedApplication.HandleAsync", updateActivity.GetTagItem("trivium.route"));
        Assert.Equal("TracedApplication.HandleAsync", updateActivity.GetTagItem("trivium.handler"));
        Assert.Equal("Dispatched", updateActivity.GetTagItem("trivium.outcome"));

        var traceActivities = activities.Activities
            .Where(activity => activity.TraceId == updateActivity.TraceId)
            .ToArray();

        var webhook = Assert.Single(traceActivities, activity => activity.DisplayName == "trivium.webhook.request");
        var handler = Assert.Single(traceActivities, activity => activity.DisplayName == "trivium.handler.invocation");
        var telegram = Assert.Single(
            traceActivities,
            activity => activity.DisplayName == "trivium.client.request");

        Assert.Equal(1, webhook.GetTagItem("trivium.update_id"));
        Assert.Equal(updateActivity.ParentSpanId, webhook.SpanId);
        Assert.Equal(updateActivity.SpanId, handler.ParentSpanId);
        Assert.Equal(handler.SpanId, telegram.ParentSpanId);
        Assert.Equal("ok", telegram.GetTagItem("trivium.status"));
        Assert.Equal("sendMessage", telegram.GetTagItem("trivium.client.method"));
    }

    [Fact]
    public async Task HandleAsync_WithSensitivePayload_DoesNotLeakSecretsOrContentIntoLogsOrTelemetry()
    {
        // Arrange
        TracedApplication.Reset();
        using var activities = new ActivityCollector();
        using var metrics = new MetricCollector();
        var logs = new CapturingLoggerProvider();
        var fake = new FakeTelegramBotClient(BotId);
        fake.Enqueue(CreateMessage());
        await using var provider = CreateProvider(fake, logs);
        const string sensitiveUpdate = $"/trace {SensitiveText}";
        var context = CreateContext(provider, CreateUpdateJson(sensitiveUpdate));
        var unknownContext = CreateContext(provider, CreateUnknownUpdateJson(updateId: 2));

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);
        await TriviumWebhookEndpoint.HandleAsync(unknownContext);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(StatusCodes.Status200OK, unknownContext.Response.StatusCode);
        Assert.NotEmpty(logs.Entries);

        var telemetryText = string.Join(
            '\n',
            activities.Activities.SelectMany(activity =>
                activity.TagObjects.Select(pair => $"{pair.Key}={pair.Value}")));

        var metricText = string.Join(
            '\n',
            metrics.Measurements.SelectMany(measurement =>
                measurement.Tags.Select(pair => $"{pair.Key}={pair.Value}")));

        var combined = string.Join('\n', logs.AllText, telemetryText, metricText);

        Assert.DoesNotContain(Secret, combined, StringComparison.Ordinal);
        Assert.DoesNotContain(Token, combined, StringComparison.Ordinal);
        Assert.DoesNotContain("super-secret-bot-token", combined, StringComparison.Ordinal);
        Assert.DoesNotContain("secret-callback-payload", combined, StringComparison.Ordinal);
        Assert.DoesNotContain("file-secret-url", combined, StringComparison.Ordinal);
        Assert.DoesNotContain("+15551234567", combined, StringComparison.Ordinal);
        Assert.DoesNotContain("sensitive text", combined, StringComparison.OrdinalIgnoreCase);
    }

    private static Activity GetSingleActivity(ActivityCollector collector, string displayName)
    {
        var matches = collector.Activities
            .Where(activity =>
                string.Equals(activity.DisplayName, displayName, StringComparison.Ordinal) &&
                Equals(activity.GetTagItem("trivium.bot_id"), BotId))
            .ToArray();

        return Assert.Single(matches);
    }

    private static ServiceProvider CreateProvider(
        FakeTelegramBotClient fake,
        CapturingLoggerProvider? logs = null)
    {
        logs ??= new CapturingLoggerProvider();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logs));
        services.AddTrivium<TracedApplication>(builder => builder.AddBot(
            "main",
            bot => bot
                .UseWebhook(options => options.Secret = Secret)
                .WithToken(Token)
                .WithUsername("traced_bot")));

        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>(
            "main",
            new InstrumentedTelegramBotClient(fake, BotId, "main")));

        services.AddSingleton<IHostApplicationLifetime>(new RecordingApplicationLifetime());

        return services.BuildServiceProvider();
    }

    private static DefaultHttpContext CreateContext(IServiceProvider provider, string body)
    {
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        var context = new DefaultHttpContext
        {
            RequestServices = provider,
            Request =
            {
                Method = HttpMethods.Post,
                ContentType = "application/json",
                ContentLength = bodyBytes.Length,
                Body = new MemoryStream(bodyBytes)
            }
        };

        context.Request.RouteValues["botId"] = BotId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        context.Connection.RemoteIpAddress = IPAddress.Loopback;
        context.Request.Headers[TriviumWebhookEndpoint.SecretHeader] = Secret;

        return context;
    }

    private static string CreateUpdateJson(string text)
    {
        var update = UpdateBuilder.CreateMessage(text, updateId: 1);

        return JsonSerializer.Serialize(update, JsonBotSerializerContext.Default.Update);
    }

    private static string CreateUnknownUpdateJson(int updateId)
    {
        var update = UpdateBuilder.CreateUnknown(updateId);

        return JsonSerializer.Serialize(update, JsonBotSerializerContext.Default.Update);
    }

    private static Message CreateMessage()
    {
        return new Message
        {
            Id = 1,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 1,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        };
    }
}
