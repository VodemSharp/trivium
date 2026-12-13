using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Trivium.IntegrationTests.Webhooks;

internal sealed class WebhookHost : IAsyncDisposable
{
    private WebhookHost(WebApplication app, HttpClient client)
    {
        App = app;
        Client = client;
    }

    internal WebApplication App { get; }

    internal HttpClient Client { get; }

    internal static async Task<WebhookHost> StartAsync(
        Action<IServiceCollection>? configureServices,
        Action<WebApplication> map,
        CancellationToken ct)
    {
        var builder = WebApplication.CreateBuilder();

        builder.WebHost.UseTestServer();
        builder.Services.AddLogging();
        configureServices?.Invoke(builder.Services);

        var app = builder.Build();

        map(app);

        await app.StartAsync(ct);

        var client = app.GetTestClient();

        return new WebhookHost(app, client);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();

        await App.StopAsync();
        await App.DisposeAsync();
    }
}
