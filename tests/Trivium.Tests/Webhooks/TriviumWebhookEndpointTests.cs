using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.AspNetCore;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Tests.Fixtures;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Webhooks;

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

    private static ServiceProvider CreateProvider(
        Action<WebhookOptions>? configureWebhook = null,
        IUpdateIngress? ingress = null,
        BotTransport transport = BotTransport.Webhook,
        IUpdateMiddleware? middleware = null)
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
}
