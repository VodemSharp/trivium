using System.Diagnostics;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Hosting.Telemetry;
using Trivium.Testing.Fakes;

namespace Trivium.Tests.Scenarios.Hosting.Telemetry;

public sealed class TelegramClientDecoratorTests
{
    private const long SuccessBotId = 917010;
    private const long FailureBotId = 917011;

    [Fact]
    public async Task InstrumentedTelegramBotClient_WhenTheRequestSucceeds_RecordsActivityAndMetrics()
    {
        // Arrange
        using var activities = new ActivityCollector();
        using var metrics = new MetricCollector();
        var fake = new FakeTelegramBotClient(SuccessBotId);
        fake.Enqueue(CreateBotFullInfo());
        var client = new InstrumentedTelegramBotClient(fake, SuccessBotId, "main");
        var request = new GetMeRequest();

        // Act
        var user = await client.SendRequest(request, CancellationToken.None);

        // Assert
        Assert.Equal(1, user.Id);

        var matchingActivities = activities.Activities
            .Where(activity => Equals(activity.GetTagItem("trivium.bot_id"), SuccessBotId))
            .ToArray();

        var activity = Assert.Single(matchingActivities);

        Assert.Equal("trivium.client.request", activity.DisplayName);
        Assert.Equal(SuccessBotId, activity.GetTagItem("trivium.bot_id"));
        Assert.Equal("main", activity.GetTagItem("trivium.bot_name"));
        Assert.Equal(request.MethodName, activity.GetTagItem("trivium.client.method"));
        Assert.Equal("ok", activity.GetTagItem("trivium.status"));

        var matchingCounters = metrics.For("trivium.client.request.count")
            .Where(measurement => Equals(measurement.Tag("trivium.bot_id"), SuccessBotId))
            .ToArray();

        var counter = Assert.Single(matchingCounters);

        Assert.Equal(1, counter.Value);
        Assert.Equal("ok", counter.Tag("trivium.status"));
        Assert.Equal(request.MethodName, counter.Tag("trivium.client.method"));
        var matchingDurations = metrics.For("trivium.client.request.duration")
            .Where(measurement => Equals(measurement.Tag("trivium.bot_id"), SuccessBotId))
            .ToArray();

        Assert.Single(matchingDurations);
    }

    [Fact]
    public async Task InstrumentedTelegramBotClient_WhenTheApiRejects_RecordsTheErrorCodeAndRethrows()
    {
        // Arrange
        using var activities = new ActivityCollector();
        using var metrics = new MetricCollector();
        var client = new InstrumentedTelegramBotClient(new ThrowingTelegramBotClient(), FailureBotId, "main");
        var request = new GetMeRequest();

        // Act
        var exception = await Assert.ThrowsAsync<ApiRequestException>(
            () => client.SendRequest(request, CancellationToken.None));

        // Assert
        Assert.Equal(403, exception.ErrorCode);

        var matchingActivities = activities.Activities
            .Where(activity => Equals(activity.GetTagItem("trivium.bot_id"), FailureBotId))
            .ToArray();

        var activity = Assert.Single(matchingActivities);

        Assert.Equal("403", activity.GetTagItem("trivium.status"));
        Assert.Equal(ActivityStatusCode.Error, activity.Status);

        var matchingMetrics = metrics.For("trivium.client.request.count")
            .Where(measurement => Equals(measurement.Tag("trivium.bot_id"), FailureBotId))
            .ToArray();

        var counter = Assert.Single(matchingMetrics);

        Assert.Equal("403", counter.Tag("trivium.status"));
    }

    private static BotFullInfo CreateBotFullInfo()
    {
        return new BotFullInfo
        {
            Id = 1,
            FirstName = "Tester",
            IsBot = true,
            Username = "test_bot"
        };
    }

    private sealed class ThrowingTelegramBotClient : ITelegramBotClient
    {
        public long BotId => 100;

        public bool LocalBotServer => false;

        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

        public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();

        public event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest
        {
            add { }
            remove { }
        }

        public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived
        {
            add { }
            remove { }
        }

        public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
        {
            throw new ApiRequestException("Forbidden", 403);
        }

        public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
        {
            throw new InvalidOperationException("not used");
        }

        public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
        {
            throw new InvalidOperationException("not used");
        }

        public Task<bool> TestApi(CancellationToken ct)
        {
            throw new InvalidOperationException("not used");
        }
    }
}
