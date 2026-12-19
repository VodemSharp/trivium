using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Webhooks;
using Trivium.Testing.Fakes;

namespace Trivium.Tests.Scenarios.AspNetCore.Webhooks;

public sealed class WebhookManagementTests
{
    private const string Secret = "webhook-secret";
    private const string WebhookUrl = "https://example.com/trivium/bots/100/updates";

    [Fact]
    public async Task StartAsync_WhenNoWebhookExists_RegistersItWithTheSecretAndAllowedUpdates()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(string.Empty));
        client.Enqueue(true);

        await using var provider = CreateProvider(client);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Collection(
            client.Requests,
            static request => Assert.IsType<GetWebhookInfoRequest>(request),
            request =>
            {
                var set = Assert.IsType<SetWebhookRequest>(request);

                Assert.Equal(WebhookUrl, set.Url);
                Assert.Equal(Secret, set.SecretToken);
                Assert.Equal(new[]
                {
                    UpdateType.Message
                }, set.AllowedUpdates);

                Assert.False(set.DropPendingUpdates);
                Assert.Null(set.MaxConnections);
                Assert.Null(set.IpAddress);
                Assert.Null(set.Certificate);
            });
    }

    [Fact]
    public async Task StartAsync_WhenAnotherWebhookExistsAndOverwriteExistingIsFalse_SkipsRegistration()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo("https://other.example.com/hook"));

        await using var provider = CreateProvider(client);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.Requests);
        Assert.IsType<GetWebhookInfoRequest>(request);
    }

    [Fact]
    public async Task StartAsync_WhenTheWebhookAlreadyPointsToTheConfiguredUrl_SkipsRegistration()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(WebhookUrl));

        await using var provider = CreateProvider(client);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.Requests);
        Assert.IsType<GetWebhookInfoRequest>(request);
    }

    [Fact]
    public async Task StartAsync_WhenOverwriteExistingIsTrue_ReplacesTheWebhook()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(true);

        await using var provider = CreateProvider(client, options => options.OverwriteExisting = true);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var request = Assert.Single(client.Requests);
        var set = Assert.IsType<SetWebhookRequest>(request);
        Assert.Equal(WebhookUrl, set.Url);
    }

    [Fact]
    public async Task StartAsync_WhenOverwriteExistingIsTrue_PostsTheExpectedPayload()
    {
        // Arrange
        var handler = new RecordingHandler();
        using var httpClient = new HttpClient(handler);
        var client = new TelegramBotClient("100:secret", httpClient);

        await using var provider = CreateProvider(client, options => options.OverwriteExisting = true);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        Assert.Equal(HttpMethod.Post, handler.Method);

        var requestUri = handler.RequestUri;
        Assert.NotNull(requestUri);
        Assert.EndsWith("/setWebhook", requestUri.AbsolutePath, StringComparison.Ordinal);

        var body = Assert.IsType<string>(handler.Body);

        using var payload = JsonDocument.Parse(body);
        var root = payload.RootElement;
        var allowedUpdates = root.GetProperty("allowed_updates")
            .EnumerateArray()
            .Select(static item => item.GetString())
            .ToArray();

        Assert.Equal(WebhookUrl, root.GetProperty("url").GetString());
        Assert.Equal(Secret, root.GetProperty("secret_token").GetString());
        Assert.Equal("message", Assert.Single(allowedUpdates));
    }

    [Fact]
    public async Task StartAsync_WhenTheUrlIsHttpInProduction_Throws()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);

        await using var provider = CreateProvider(client, options => options.Url = "http://example.com/hook");
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        var exception = await Assert.ThrowsAsync<TriviumConfigurationException>(() => service.StartAsync(ct));

        // Assert
        Assert.Contains("HTTPS", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_WhenTheUrlIsHttpLoopbackInDevelopment_RegistersIt()
    {
        // Arrange
        const string loopbackUrl = "http://localhost:5000/trivium/bots/100/updates";

        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(string.Empty));
        client.Enqueue(true);

        await using var provider = CreateProvider(
            client,
            options => options.Url = loopbackUrl,
            "Development");

        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var set = Assert.IsType<SetWebhookRequest>(client.Requests[1]);
        Assert.Equal(loopbackUrl, set.Url);
    }

    [Fact]
    public async Task StartAsync_WhenManagementOptionsAreConfigured_ForwardsThem()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(string.Empty));
        client.Enqueue(true);

        await using var provider = CreateProvider(client, options =>
        {
            options.AllowedUpdates = new[]
            {
                UpdateType.CallbackQuery
            };

            options.DropPendingUpdates = true;
            options.MaxConnections = 10;
            options.IpAddress = "203.0.113.7";
        });

        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.StartAsync(ct);

        // Assert
        var set = Assert.IsType<SetWebhookRequest>(client.Requests[1]);

        Assert.Equal(new[]
        {
            UpdateType.CallbackQuery
        }, set.AllowedUpdates);

        Assert.True(set.DropPendingUpdates);
        Assert.Equal(10, set.MaxConnections);
        Assert.Equal("203.0.113.7", set.IpAddress);
    }

    [Fact]
    public async Task StartAsync_WhenACertificateIsConfigured_UploadsIt()
    {
        // Arrange
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pem");
        var ct = TestContext.Current.CancellationToken;

        await File.WriteAllTextAsync(path, "certificate", ct);

        try
        {
            var client = new FakeTelegramBotClient(100);
            client.Enqueue(CreateInfo(string.Empty));
            client.Enqueue(true);

            await using var provider = CreateProvider(client, options => options.CertificatePath = path);
            var service = GetService(provider);

            // Act
            await service.StartAsync(ct);

            // Assert
            var set = Assert.IsType<SetWebhookRequest>(client.Requests[1]);
            var certificate = Assert.IsType<InputFileStream>(set.Certificate);

            Assert.Equal(Path.GetFileName(path), certificate.FileName);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task StopAsync_WhenDeleteOnShutdown_DeletesTheWebhook()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(string.Empty));
        client.Enqueue(true);

        await using var provider = CreateProvider(client, options => options.DeleteOnShutdown = true);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        // Act
        await service.StopAsync(ct);

        // Assert
        var delete = Assert.IsType<DeleteWebhookRequest>(client.Requests[2]);

        Assert.False(delete.DropPendingUpdates);
    }

    [Fact]
    public async Task StopAsync_WhenTheWebhookAlreadyPointsToTheConfiguredUrl_DeletesIt()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(WebhookUrl));

        await using var provider = CreateProvider(client, options => options.DeleteOnShutdown = true);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        // Act
        await service.StopAsync(ct);

        // Assert
        var delete = Assert.IsType<DeleteWebhookRequest>(client.Requests[1]);

        Assert.False(delete.DropPendingUpdates);
    }

    [Fact]
    public async Task StopAsync_WhenDropPendingUpdatesIsSet_ForwardsIt()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo(string.Empty));
        client.Enqueue(true);

        await using var provider = CreateProvider(client, options =>
        {
            options.DeleteOnShutdown = true;
            options.DropPendingUpdates = true;
        });

        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        // Act
        await service.StopAsync(ct);

        // Assert
        var delete = Assert.IsType<DeleteWebhookRequest>(client.Requests[2]);

        Assert.True(delete.DropPendingUpdates);
    }

    [Fact]
    public async Task StopAsync_WhenTheWebhookWasNotManaged_DoesNotDeleteIt()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(CreateInfo("https://other.example.com/hook"));

        await using var provider = CreateProvider(client, options => options.DeleteOnShutdown = true);
        var service = GetService(provider);
        var ct = TestContext.Current.CancellationToken;

        await service.StartAsync(ct);

        // Act
        await service.StopAsync(ct);

        // Assert
        var request = Assert.Single(client.Requests);
        Assert.IsType<GetWebhookInfoRequest>(request);
    }

    [Fact]
    public void AddTrivium_WhenWebhookManagementIsUsedWithoutTheWebhookTransport_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() =>
            services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .UseWebhookManagement(options => options.Url = WebhookUrl)
                    .WithToken("100:secret"))));

        // Assert
        Assert.Contains("webhook transport", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddTrivium_WhenTheWebhookUrlIsMissing_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() =>
            services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
                "main",
                bot => bot
                    .UseWebhook(options => options.Secret = Secret)
                    .UseWebhookManagement(_ => { })
                    .WithToken("100:secret"))));

        // Assert
        Assert.Contains("webhook URL", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AddTrivium_WhenMaxConnectionsIsOutOfRange_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(() =>
            services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
                "main",
                bot => bot
                    .UseWebhook(options => options.Secret = Secret)
                    .UseWebhookManagement(options =>
                    {
                        options.Url = WebhookUrl;
                        options.MaxConnections = 101;
                    })
                    .WithToken("100:secret"))));

        // Assert
        Assert.Contains("connection limit", exception.Message, StringComparison.Ordinal);
    }

    private static BotWebhookManagementService GetService(IServiceProvider provider)
    {
        return provider.GetServices<IHostedService>().OfType<BotWebhookManagementService>().Single();
    }

    private static WebhookInfo CreateInfo(string url)
    {
        return new WebhookInfo
        {
            Url = url
        };
    }

    private static ServiceProvider CreateProvider(
        ITelegramBotClient client,
        Action<WebhookManagementOptions>? configureManagement = null,
        string environmentName = "Production")
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment(environmentName));
        services.AddTrivium<PollingRecordingApplication>(builder => builder.AddBot(
            "main",
            bot =>
            {
                bot.UseWebhook(options => { options.Secret = Secret; });

                bot.UseWebhookManagement(options =>
                {
                    options.Url = WebhookUrl;

                    configureManagement?.Invoke(options);
                });

                bot.WithToken("100:secret");
                bot.WithUsername("test_bot");
            }));

        services.Replace(ServiceDescriptor.KeyedSingleton("main", client));

        return services.BuildServiceProvider();
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        internal HttpMethod? Method { get; private set; }
        internal Uri? RequestUri { get; private set; }
        internal string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken ct)
        {
            Method = request.Method;
            RequestUri = request.RequestUri;

            if (request.Content is not null)
            {
                Body = await request.Content.ReadAsStringAsync(ct);
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                RequestMessage = request,
                Content = new StringContent("""{"ok":true,"result":true}""", Encoding.UTF8, "application/json")
            };
        }
    }

    private sealed class TestHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Trivium.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
