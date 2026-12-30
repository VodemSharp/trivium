using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Trivium.AspNetCore;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Routing;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Quickstart;

internal sealed class SampleOptions
{
    public string Token { get; init; } = string.Empty;

    public string Username { get; init; } = string.Empty;

    public string WebhookSecret { get; init; } = string.Empty;
}

internal static class QuickstartExamples
{
    [SuppressMessage("AsyncFixer", "AsyncFixer01", Justification = "Snippet mirrors top-level Program.cs.")]
    internal static async Task RunPollingAsync(string[] args)
    {
        #region polling-host
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddTrivium<TriviumApplication>((trivium, provider) =>
        {
            var result = provider.GetRequiredService<IOptions<SampleOptions>>();
            var options = result.Value;

            trivium.AddBot("main", bot =>
            {
                bot.UsePolling();
                bot.WithToken(options.Token);
                bot.WithUsername(options.Username);
            });
        });

        builder.Services.AddTriviumHealthChecks();

        var app = builder.Build();

        app.MapGet("/", () => Results.Text("Trivium polling bot. Health checks are at /health."));
        app.MapHealthChecks("/health");

        await app.RunAsync();
        #endregion polling-host
    }

    [SuppressMessage("AsyncFixer", "AsyncFixer01", Justification = "Snippet mirrors top-level Program.cs.")]
    internal static async Task RunWebhookAsync(string[] args)
    {
        #region webhook-host
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddTrivium<TriviumApplication>((trivium, provider) =>
        {
            var result = provider.GetRequiredService<IOptions<SampleOptions>>();
            var options = result.Value;

            trivium.AddBot("main", bot =>
            {
                bot.UseWebhook(webhook =>
                {
                    webhook.Secret = options.WebhookSecret;
                    webhook.AckMode = AckMode.AfterProcess;
                    webhook.HandlerTimeout = TimeSpan.FromSeconds(10);
                });

                bot.WithToken(options.Token);
                bot.WithUsername(options.Username);
            });
        });

        builder.Services.AddTriviumWebhook();
        builder.Services.AddTriviumHealthChecks();

        var app = builder.Build();

        app.MapTriviumWebhook(); // POST /trivium/bots/{botId}/updates
        app.MapTriviumHealth();  // GET /health

        await app.RunAsync();
        #endregion webhook-host
    }
}

[BotController]
[Bot("docs-quickstart-polling")]
internal static class EchoController
{
    #region echo-handler
    [MessageCommand("/echo")]
    [CommandDescription("Echo the remaining text: /echo <text>.")]
    public static Task EchoAsync(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        return args.IsEmpty
            ? ctx.ReplyAsync("Usage: /echo <text>", ct)
            : ctx.ReplyAsync(args.Raw, ct);
    }
    #endregion echo-handler
}
