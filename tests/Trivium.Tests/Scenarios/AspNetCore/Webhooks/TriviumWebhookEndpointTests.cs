using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.AspNetCore;
using Trivium.AspNetCore.Webhooks;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;

namespace Trivium.Tests.Scenarios.AspNetCore.Webhooks;

[Collection(PollingFixture.Name)]
public sealed class TriviumWebhookEndpointTests
{
    private const string Secret = "webhook-secret";

    [Fact]
    public async Task HandleAsync_WithAValidSecret_DispatchesAndReturns200()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheSecretHeaderIsMissing_Returns401WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson(), secret: null);

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheSecretHeaderIsEmpty_Returns401WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson(), secret: string.Empty);

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheSecretIsWrong_Returns403WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson(), secret: "wrong-secret");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WithThePreviousSecretInsideTheRotationWindow_Dispatches()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);

        await using var provider = CreateProvider(
            options =>
            {
                options.PreviousSecret = "previous-secret";
                options.PreviousSecretExpiresAt = now.AddMinutes(30);
            },
            timeProvider: clock);

        var context = CreateContext(provider, CreateUpdateJson(), secret: "previous-secret");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WithThePreviousSecretAfterTheRotationWindow_Returns403WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);

        await using var provider = CreateProvider(
            options =>
            {
                options.PreviousSecret = "previous-secret";
                options.PreviousSecretExpiresAt = now.AddMinutes(-1);
            },
            timeProvider: clock);

        var context = CreateContext(provider, CreateUpdateJson(), secret: "previous-secret");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WithThePreviousSecretAtTheRotationDeadline_Returns403WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);

        await using var provider = CreateProvider(
            options =>
            {
                options.PreviousSecret = "previous-secret";
                options.PreviousSecretExpiresAt = now;
            },
            timeProvider: clock);

        var context = CreateContext(provider, CreateUpdateJson(), secret: "previous-secret");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheRemoteAddressIsInTheAllowlist_Dispatches()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(
            options => options.AllowedNetworks.Add(IPNetwork.Parse("127.0.0.0/8")));

        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenAnIPv4MappedAddressIsInTheAllowlist_Dispatches()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(
            options => options.AllowedNetworks.Add(IPNetwork.Parse("127.0.0.0/8")));

        var context = CreateContext(provider, CreateUpdateJson());
        context.Connection.RemoteIpAddress = IPAddress.Parse("::ffff:127.0.0.1");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheRemoteAddressIsOutsideTheAllowlist_Returns403WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(
            options => options.AllowedNetworks.Add(IPNetwork.Parse("10.0.0.0/8")));

        var context = CreateContext(provider, CreateUpdateJson());
        context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.10");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheRemoteAddressIsMissingAndAnAllowlistIsSet_Returns403()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(
            options => options.AllowedNetworks.Add(IPNetwork.Parse("127.0.0.0/8")));

        var context = CreateContext(provider, CreateUpdateJson());
        context.Connection.RemoteIpAddress = null;

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheBotIdIsUnknown_Returns404()
    {
        // Arrange
        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson(), botId: "999");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheBotIdIsNotNumeric_Returns404()
    {
        // Arrange
        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson(), botId: "not-a-number");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheBotDoesNotUseWebhook_Returns404()
    {
        // Arrange
        await using var provider = CreateProvider(transport: BotTransport.Polling);
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheContentTypeIsNotJson_Returns415()
    {
        // Arrange
        await using var provider = CreateProvider();
        var context = CreateContext(provider, CreateUpdateJson(), contentType: "text/plain");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status415UnsupportedMediaType, context.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheBodyIsMalformed_Returns400()
    {
        // Arrange
        await using var provider = CreateProvider();
        var context = CreateContext(provider, "{not json");

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheJsonExceedsTheDepthLimit_Returns400WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(options =>
        {
            options.MaxJsonDepth = 2;
        });

        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenTheBodyExceedsTheLimit_Returns413()
    {
        // Arrange
        await using var provider = CreateProvider(options =>
        {
            options.MaxBodySizeBytes = 8;
        });

        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status413PayloadTooLarge, context.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheServerLimitIsLower_KeepsTheServerLimit()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider();
        var feature = new MaxRequestBodySizeFeature
        {
            MaxRequestBodySize = 64L * 1024
        };

        var context = CreateContext(provider, CreateUpdateJson());
        context.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(64L * 1024, feature.MaxRequestBodySize);
    }

    [Fact]
    public async Task HandleAsync_WhenTheServerLimitIsUnset_AppliesTheConfiguredLimit()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        await using var provider = CreateProvider(options =>
        {
            options.MaxBodySizeBytes = 4096;
        });

        var feature = new MaxRequestBodySizeFeature();
        var context = CreateContext(provider, CreateUpdateJson());
        context.Features.Set<IHttpMaxRequestBodySizeFeature>(feature);

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(4096L, feature.MaxRequestBodySize);
    }

    [Fact]
    public async Task HandleAsync_WhenAnIngressFilterAcknowledges_Returns200WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var ingress = new UpdateIngress([
            new DelegateIngressFilter((_, _, _) => IngressOutcome.Acknowledge)
        ]);

        await using var provider = CreateProvider(ingress: ingress);
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task HandleAsync_WhenAnIngressFilterDefers_Returns409WithoutDispatch()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var ingress = new UpdateIngress([
            new DelegateIngressFilter((_, _, _) => IngressOutcome.Defer)
        ]);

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
    public async Task HandleAsync_WhenThePipelineFails_Returns500()
    {
        // Arrange
        await using var provider = CreateProvider(middleware: new ThrowingMiddleware());
        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("1", context.Response.Headers.RetryAfter.ToString());
    }

    [Fact]
    public async Task HandleAsync_WhenTheConcurrencyLimitIsReached_Returns503()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var middleware = new BlockingMiddleware();

        await using var provider = CreateProvider(
            configureWebhook: options =>
            {
                options.ConcurrencyLimit = 1;
                options.RetryAfterSeconds = 7;
            },
            middleware: middleware,
            addWebhookServices: true);

        var first = CreateContext(provider, CreateUpdateJson());
        var firstRequest = TriviumWebhookEndpoint.HandleAsync(first);

        try
        {
            await middleware.Entered;

            var second = CreateContext(provider, CreateUpdateJson());

            // Act
            await TriviumWebhookEndpoint.HandleAsync(second);

            // Assert
            Assert.Equal(StatusCodes.Status503ServiceUnavailable, second.Response.StatusCode);
            Assert.Equal("7", second.Response.Headers.RetryAfter.ToString());
        }
        finally
        {
            middleware.Release();
        }

        await firstRequest;
        Assert.Equal(StatusCodes.Status200OK, first.Response.StatusCode);
    }

    [Fact]
    public async Task HandleAsync_WhenTheHandlerTimesOut_Returns500()
    {
        // Arrange
        await using var provider = CreateProvider(
            configureWebhook: options =>
            {
                options.HandlerTimeout = TimeSpan.FromMilliseconds(100);
                options.RetryAfterSeconds = 3;
            },
            middleware: new NeverCompletingMiddleware());

        var context = CreateContext(provider, CreateUpdateJson());

        // Act
        await TriviumWebhookEndpoint.HandleAsync(context);

        // Assert
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("3", context.Response.Headers.RetryAfter.ToString());
    }

    [Fact]
    public void MapTriviumWebhook_WhenThePatternHasNoBotId_Throws()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        using var app = builder.Build();

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => app.MapTriviumWebhook("/trivium/updates"));

        // Assert
        Assert.Contains("{botId}", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MapTriviumWebhook_WhenAfterEnqueueIsUsedWithoutAddTriviumWebhook_Throws()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();

        builder.Services.AddLogging();
        builder.Services.AddTrivium<PollingRecordingApplication>(trivium => trivium.AddBot(
            "main",
            bot => bot
                .UseWebhook(options =>
                {
                    options.Secret = Secret;
                    options.AckMode = AckMode.AfterEnqueue;
                })
                .WithToken("100:secret")));

        using var app = builder.Build();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => app.MapTriviumWebhook());

        // Assert
        Assert.Contains("AddTriviumWebhook", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MapTriviumWebhook_WhenAConcurrencyLimitIsUsedWithoutAddTriviumWebhook_Throws()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();

        builder.Services.AddLogging();
        builder.Services.AddTrivium<PollingRecordingApplication>(trivium => trivium.AddBot(
            "main",
            bot => bot
                .UseWebhook(options =>
                {
                    options.Secret = Secret;
                    options.ConcurrencyLimit = 1;
                })
                .WithToken("100:secret")));

        using var app = builder.Build();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => app.MapTriviumWebhook());

        // Assert
        Assert.Contains("concurrency limit", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddTriviumWebhook_WithoutAddTrivium_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            services.AddTriviumWebhook);

        // Assert
        Assert.Contains("AddTrivium", exception.Message, StringComparison.Ordinal);
    }

    private static ServiceProvider CreateProvider(
        Action<WebhookOptions>? configureWebhook = null,
        IUpdateIngress? ingress = null,
        BotTransport transport = BotTransport.Webhook,
        IUpdateMiddleware? middleware = null,
        bool addWebhookServices = false,
        TimeProvider? timeProvider = null)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
            "main",
            bot =>
            {
                if (transport is BotTransport.Webhook)
                {
                    bot.UseWebhook(options =>
                    {
                        options.Secret = Secret;

                        configureWebhook?.Invoke(options);
                    });
                }
                else
                {
                    bot.UsePolling();
                }

                bot.WithToken("100:secret");
                bot.WithUsername("test_bot");
            }));

        if (addWebhookServices)
        {
            services.AddTriviumWebhook();
        }

        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("main", new FakeTelegramBotClient(100)));
        services.AddSingleton<IHostApplicationLifetime>(new RecordingApplicationLifetime());

        if (ingress is not null)
        {
            services.AddSingleton(ingress);
        }

        if (middleware is not null)
        {
            services.AddSingleton(middleware);
        }

        if (timeProvider is not null)
        {
            services.AddSingleton(timeProvider);
        }

        return services.BuildServiceProvider();
    }

    private static DefaultHttpContext CreateContext(
        IServiceProvider provider,
        string body,
        string? secret = Secret,
        string contentType = "application/json",
        string botId = "100")
    {
        var bodyBytes = Encoding.UTF8.GetBytes(body);
        var context = new DefaultHttpContext
        {
            RequestServices = provider,
            Request =
            {
                Method = HttpMethods.Post,
                ContentType = contentType,
                ContentLength = bodyBytes.Length,
                Body = new MemoryStream(bodyBytes)
            }
        };

        context.Request.RouteValues["botId"] = botId;
        context.Connection.RemoteIpAddress = IPAddress.Loopback;

        if (secret is not null)
        {
            context.Request.Headers[TriviumWebhookEndpoint.SecretHeader] = secret;
        }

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

    private sealed class MaxRequestBodySizeFeature : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly => false;
        public long? MaxRequestBodySize { get; set; }
    }

    private sealed class ThrowingMiddleware : IUpdateMiddleware
    {
        public ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
        {
            throw new InvalidOperationException("boom");
        }
    }

    private sealed class BlockingMiddleware : IUpdateMiddleware
    {
        private readonly TaskCompletionSource _entered =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        private readonly TaskCompletionSource _release =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal Task Entered => _entered.Task;

        internal void Release()
        {
            _release.TrySetResult();
        }

        public async ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
        {
            _entered.TrySetResult();

            await _release.Task.WaitAsync(ctx.CancellationToken);

            await pipeline(ctx);
        }
    }

    private sealed class NeverCompletingMiddleware : IUpdateMiddleware
    {
        public async ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, ctx.CancellationToken);
        }
    }
}
