using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Hosting.Telemetry;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Telemetry;

public sealed class TriviumTelemetryTests
{
    private const string BotName = "main";
    private const long UpdateActivityBotId = 917001;
    private const long NoRouteBotId = 917002;
    private const long FailedBotId = 917003;
    private const long CancelledBotId = 917004;
    private const long PollingTraceBotId = 917006;

    [Fact]
    public async Task DispatchAsync_EmitsOneUpdateActivityAndHandlerActivityWithBoundedTags()
    {
        // Arrange
        using var activities = new ActivityCollector();
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "SampleController.Start"
        };

        var table = TriviumRouteTable.Create([route]);

        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [route.Id] = static (_, _) => ValueTask.CompletedTask
            });

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(
            provider,
            table,
            invoker,
            botId: UpdateActivityBotId,
            source: UpdateSource.Polling);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(UpdateActivityBotId),
            UpdateBuilder.CreateMessage(updateId: 7),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var updateActivity = GetSingleActivity(activities, "trivium.update.dispatch", UpdateActivityBotId);

        Assert.Equal(UpdateActivityBotId, updateActivity.GetTagItem("trivium.bot_id"));
        Assert.Equal(BotName, updateActivity.GetTagItem("trivium.bot_name"));
        Assert.Equal(7, updateActivity.GetTagItem("trivium.update_id"));
        Assert.Equal("Message", updateActivity.GetTagItem("trivium.update_kind"));
        Assert.Equal("Polling", updateActivity.GetTagItem("trivium.transport"));
        Assert.Equal("SampleController.Start", updateActivity.GetTagItem("trivium.route"));
        Assert.Equal("SampleController.Start", updateActivity.GetTagItem("trivium.handler"));
        Assert.Equal("Dispatched", updateActivity.GetTagItem("trivium.outcome"));

        var handlerActivity = GetSingleActivity(activities, "trivium.handler.invocation", UpdateActivityBotId);

        Assert.Equal(updateActivity.TraceId, handlerActivity.TraceId);
        Assert.Equal(updateActivity.SpanId, handlerActivity.ParentSpanId);
        Assert.Equal("SampleController.Start", handlerActivity.GetTagItem("trivium.route"));
        Assert.Equal("SampleController.Start", handlerActivity.GetTagItem("trivium.handler"));
    }

    [Fact]
    public async Task DispatchAsync_WhenNoRouteMatches_OmitsRouteAndHandlerTags()
    {
        // Arrange
        using var activities = new ActivityCollector();
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "SampleController.Start"
        };

        var table = TriviumRouteTable.Create([route]);

        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [route.Id] = static (_, _) => ValueTask.CompletedTask
            });

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, table, invoker, botId: NoRouteBotId);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(NoRouteBotId),
            UpdateBuilder.CreateMessage("no route", updateId: 8),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var updateActivity = GetSingleActivity(activities, "trivium.update.dispatch", NoRouteBotId);

        Assert.Null(updateActivity.GetTagItem("trivium.route"));
        Assert.Null(updateActivity.GetTagItem("trivium.handler"));
        Assert.Equal("Dispatched", updateActivity.GetTagItem("trivium.outcome"));
    }

    [Fact]
    public async Task DispatchAsync_WhenTheHandlerFails_RecordsFailedMetricsAndErrorStatus()
    {
        // Arrange
        using var activities = new ActivityCollector();
        using var metrics = new MetricCollector();
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "SampleController.Start"
        };

        var table = TriviumRouteTable.Create([route]);

        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [route.Id] = static (_, _) => throw new InvalidOperationException("boom")
            });

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(
            provider,
            table,
            invoker,
            errorHandler: new RecordingErrorHandler(),
            botId: FailedBotId);

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(FailedBotId),
            UpdateBuilder.CreateMessage(updateId: 9),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Failed, result);

        var updateActivity = GetSingleActivity(activities, "trivium.update.dispatch", FailedBotId);

        Assert.Equal("Failed", updateActivity.GetTagItem("trivium.outcome"));
        Assert.Equal(ActivityStatusCode.Error, updateActivity.Status);

        var received = Assert.Single(FilterByBot(metrics.For("trivium.update.received.count"), FailedBotId));

        Assert.Equal(1, received.Value);
        Assert.Equal(FailedBotId, received.Tag("trivium.bot_id"));
        Assert.Equal("Message", received.Tag("trivium.update_kind"));

        var processed = Assert.Single(FilterByBot(metrics.For("trivium.update.processed.count"), FailedBotId));

        Assert.Equal(1, processed.Value);
        Assert.Equal("Failed", processed.Tag("trivium.outcome"));

        var failed = Assert.Single(FilterByBot(metrics.For("trivium.update.failed.count"), FailedBotId));

        Assert.Equal(1, failed.Value);
        Assert.Equal("Failed", failed.Tag("trivium.outcome"));

        Assert.Single(FilterByBot(metrics.For("trivium.update.duration"), FailedBotId));
        Assert.Single(FilterByBot(metrics.For("trivium.handler.duration"), FailedBotId));
    }

    [Fact]
    public async Task DispatchAsync_WhenCancelled_RecordsCancelledOutcomeAndDoesNotCountFailure()
    {
        // Arrange
        using var activities = new ActivityCollector();
        using var metrics = new MetricCollector();
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "SampleController.Start"
        };

        var table = TriviumRouteTable.Create([route]);

        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [route.Id] = static (_, ct) => throw new OperationCanceledException(ct)
            });

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(provider, table, invoker, botId: CancelledBotId);

        // Act
        var exception = await Assert.ThrowsAsync<OperationCanceledException>(
            () => dispatcher
                .DispatchAsync(
                    new BotId(CancelledBotId),
                    UpdateBuilder.CreateMessage(updateId: 10),
                    CancellationToken.None)
                .AsTask());

        // Assert
        Assert.NotNull(exception);

        var updateActivity = GetSingleActivity(activities, "trivium.update.dispatch", CancelledBotId);

        Assert.Equal("Cancelled", updateActivity.GetTagItem("trivium.outcome"));
        Assert.NotEqual(ActivityStatusCode.Error, updateActivity.Status);

        var processed = Assert.Single(FilterByBot(metrics.For("trivium.update.processed.count"), CancelledBotId));

        Assert.Equal("Cancelled", processed.Tag("trivium.outcome"));
        Assert.Empty(FilterByBot(metrics.For("trivium.update.failed.count"), CancelledBotId));
    }

    [Fact]
    public async Task DispatchAsync_WithPollingSource_JoinsHandlerAndTelegramToTheUpdateTrace()
    {
        // Arrange
        using var activities = new ActivityCollector();
        var route = new MessageRoute(UpdateKind.Message, "/trace")
        {
            Name = "SampleController.Trace"
        };

        var table = TriviumRouteTable.Create([route]);
        var fake = new FakeTelegramBotClient(PollingTraceBotId);
        fake.Enqueue(CreateMessage());
        var invoker = new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [route.Id] = async (ctx, ct) =>
                {
                    await ctx.SendAsync("traced", ct);
                }
            });

        await using var provider = CreateProvider();
        var dispatcher = CreateDispatcher(
            provider,
            table,
            invoker,
            botId: PollingTraceBotId,
            source: UpdateSource.Polling,
            client: new InstrumentedTelegramBotClient(fake, PollingTraceBotId, BotName));

        // Act
        var result = await dispatcher.DispatchAsync(
            new BotId(PollingTraceBotId),
            UpdateBuilder.CreateMessage("/trace", updateId: 11),
            CancellationToken.None);

        // Assert
        Assert.Equal(DispatchResult.Dispatched, result);

        var updateActivity = GetSingleActivity(activities, "trivium.update.dispatch", PollingTraceBotId);

        Assert.Equal("Polling", updateActivity.GetTagItem("trivium.transport"));
        Assert.Equal("Dispatched", updateActivity.GetTagItem("trivium.outcome"));

        var trace = activities.Activities
            .Where(activity => activity.TraceId == updateActivity.TraceId)
            .ToArray();

        Assert.Contains(trace, activity => activity.DisplayName == "trivium.handler.invocation");
        Assert.Contains(trace, activity => activity.DisplayName == "trivium.client.request");
    }

    private static Activity GetSingleActivity(ActivityCollector collector, string displayName, long botId)
    {
        var matches = collector.Activities
            .Where(activity =>
                string.Equals(activity.DisplayName, displayName, StringComparison.Ordinal) &&
                Equals(activity.GetTagItem("trivium.bot_id"), botId))
            .ToArray();

        return Assert.Single(matches);
    }

    private static MetricCollector.CapturedMeasurement[] FilterByBot(
        IReadOnlyList<MetricCollector.CapturedMeasurement> measurements,
        long botId)
    {
        return [.. measurements.Where(measurement => Equals(measurement.Tag("trivium.bot_id"), botId))];
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        return services.BuildServiceProvider();
    }

    private static TriviumDispatcher CreateDispatcher(
        IServiceProvider provider,
        TriviumRouteTable table,
        IHandlerInvoker invoker,
        IUpdateErrorHandler? errorHandler = null,
        long botId = 917000,
        UpdateSource source = UpdateSource.InProcess,
        Telegram.Bot.ITelegramBotClient? client = null)
    {
        return new TriviumDispatcher(
            table,
            new Dictionary<BotId, Telegram.Bot.ITelegramBotClient>
            {
                [new BotId(botId)] = client ?? new FakeTelegramBotClient(botId)
            },
            invoker,
            provider.GetRequiredService<IServiceScopeFactory>(),
            [],
            [],
            errorHandler: errorHandler,
            botName: BotName,
            source: source);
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

    private sealed class RecordingErrorHandler : IUpdateErrorHandler
    {
        public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
        {
            return ValueTask.CompletedTask;
        }
    }
}
