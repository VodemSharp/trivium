using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.AspNetCore;
using Trivium.AspNetCore.Webhooks;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Tests.Fixtures;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Webhooks;

[Collection(PollingFixture.Name)]
public sealed class WebhookAckModeTests
{
    private const string Secret = "webhook-secret";

    [Fact]
    public async Task StartAsync_WhenAfterEnqueue_LogsTheInMemoryWarning()
    {
        // Arrange
        var logger = new ListLogger<BotWebhookDispatchService>();

        await using var provider = CreateProvider(logger: logger);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Contains(
            logger.Entries,
            static entry => entry.Level is LogLevel.Warning &&
                entry.Message.Contains("in memory", StringComparison.OrdinalIgnoreCase));

        await service.StopAsync(ct);
    }

    [Fact]
    public async Task HandleAsync_WhenAfterEnqueue_Returns200WithoutDispatching()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheQueueIsFull_Returns503()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(
            configureWebhook: options => options.RetryAfterSeconds = 5,
            queueCapacity: 1);

        var first = CreateContext(provider, CreateUpdateJson());
        var second = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(first);
        await TriviumWebhookEndpoint.HandleAsync(second);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, second.Response.StatusCode);
        Assert.Equal("5", second.Response.Headers.RetryAfter.ToString());
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheQueueIsFull_AbandonsTheIngressEntry()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var filter = new RecordingAbandonFilter();
        var ingress = new UpdateIngress([filter]);

        await using var provider = CreateProvider(ingress: ingress, queueCapacity: 1);

        var first = CreateContext(provider, CreateUpdateJson());
        var second = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(first);
        await TriviumWebhookEndpoint.HandleAsync(second);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, second.Response.StatusCode);
        Assert.Equal(1, filter.AbandonCalls);
    }

    [Fact]
    public async Task HandleAsync_WhenAnIngressFilterDefers_Returns409WithoutEnqueue()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var ingress = new UpdateIngress([new DelegateIngressFilter((_, _, _) => IngressOutcome.Defer)]);

        await using var provider = CreateProvider(ingress: ingress);
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
        Assert.Equal("1", context.Response.Headers.RetryAfter.ToString());
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenAnIngressFilterAcknowledges_Returns200WithoutEnqueue()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var ingress = new UpdateIngress([new DelegateIngressFilter((_, _, _) => IngressOutcome.Acknowledge)]);

        await using var provider = CreateProvider(ingress: ingress);
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task StartAsync_WhenAnUpdateIsQueued_DispatchesIt()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);

        await service.StopAsync(ct);
    }

    [Fact]
    public async Task StopAsync_WhenAnUpdateIsQueued_DrainsIt()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        var context = CreateContext(provider, CreateUpdateJson());
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Act
        await service.StopAsync(ct);

        // Assert
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task StartAsync_WhenAQueuedHandlerTimesOut_LogsTheTimeout()
    {
        // Arrange
        var logger = new ListLogger<BotWebhookDispatchService>();

        await using var provider = CreateProvider(
            configureWebhook: options => options.HandlerTimeout = TimeSpan.FromMilliseconds(50),
            logger: logger,
            middleware: new NeverCompletingMiddleware());

        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        var context = CreateContext(provider, CreateUpdateJson());

        try
        {
            // Act
            await TriviumWebhookEndpoint.HandleAsync(context);

            // Assert
            Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);

            for (var attempt = 0; attempt < 250 && !logger.Contains("timed out", LogLevel.Warning); attempt++)
            {
                await Task.Delay(20, ct);
            }

            Assert.True(logger.Contains("timed out", LogLevel.Warning));
        }
        finally
        {
            await service.StopAsync(ct);
        }
    }

    private static BotWebhookDispatchService GetService(IServiceProvider provider)
    {
        return provider.GetServices<IHostedService>().OfType<BotWebhookDispatchService>().Single();
    }

    private static ServiceProvider CreateProvider(
        Action<WebhookOptions>? configureWebhook = null,
        IUpdateIngress? ingress = null,
        int queueCapacity = 8,
        ILogger<BotWebhookDispatchService>? logger = null,
        IUpdateMiddleware? middleware = null)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
            "main",
            bot =>
            {
                bot.UseWebhook(options =>
                {
                    options.Secret = Secret;
                    options.AckMode = AckMode.AfterEnqueue;
                    options.QueueCapacity = queueCapacity;

                    configureWebhook?.Invoke(options);
                });

                bot.WithToken("100:secret");
                bot.WithUsername("test_bot");
            }));

        services.AddTriviumWebhook();

        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("main", new FakeTelegramBotClient(100)));

        if (logger is not null)
        {
            services.Replace(ServiceDescriptor.Singleton(logger));
        }

        services.AddSingleton<IHostApplicationLifetime>(new RecordingApplicationLifetime());

        if (ingress is not null)
        {
            services.AddSingleton(ingress);
        }

        if (middleware is not null)
        {
            services.AddSingleton(middleware);
        }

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

        context.Request.RouteValues["botId"] = "100";
        context.Request.Headers[TriviumWebhookEndpoint.SecretHeader] = Secret;

        return context;
    }

    private static string CreateUpdateJson()
    {
        return JsonSerializer.Serialize(UpdateBuilder.CreateMessage(), JsonBotSerializerContext.Default.Update);
    }

    private sealed class DelegateIngressFilter(Func<BotId, Update, CancellationToken, IngressOutcome> filter)
        : IUpdateIngressFilter
    {
        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return new ValueTask<IngressOutcome>(filter(botId, update, ct));
        }
    }

    private sealed class RecordingAbandonFilter : IUpdateIngressFilter
    {
        public int AbandonCalls { get; private set; }

        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return ValueTask.FromResult(IngressOutcome.Continue);
        }

        public ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
        {
            AbandonCalls++;

            return ValueTask.CompletedTask;
        }
    }

    private sealed class NeverCompletingMiddleware : IUpdateMiddleware
    {
        public async ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ctx.CancellationToken);
        }
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        private readonly Lock _sync = new();
        private readonly List<(LogLevel Level, string Message)> _entries = [];

        internal IReadOnlyList<(LogLevel Level, string Message)> Entries
        {
            get
            {
                lock (_sync)
                {
                    return [.. _entries];
                }
            }
        }

        internal bool Contains(string text, LogLevel level)
        {
            lock (_sync)
            {
                return _entries.Any(entry =>
                    entry.Level == level &&
                    entry.Message.Contains(text, StringComparison.OrdinalIgnoreCase));
            }
        }

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            lock (_sync)
            {
                _entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }
}
