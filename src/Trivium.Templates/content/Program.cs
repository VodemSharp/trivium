using Microsoft.Extensions.Options;
#if (UseWebhook)
using Trivium.AspNetCore;
#endif
#if (UsePostgres)
using Npgsql;
#endif
using Trivium.Bot.Template.Options;
#if (UsePostgres)
using Trivium.Bot.Template.Persistence;
#endif
using Trivium.Generated;
using Trivium.Hosting;
#if (UseWebhook)
using Trivium.Hosting.Configuration;
#endif
using Trivium.Hosting.Health;

#if (UsePostgres)
if (args.Contains("--migrate", StringComparer.Ordinal))
{
    Environment.ExitCode = await MigrationCommand.RunAsync(args);

    return;
}
#endif

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

#if (UsePostgres)
var connectionString = builder.Configuration.GetConnectionString("trivium");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Set ConnectionStrings:trivium before running the bot.");
}

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<ConversationStateStore>();
builder.Services.AddSingleton(TimeProvider.System);
#endif

builder.Services.AddTrivium<TriviumApplication>((trivium, provider) =>
{
    var result = provider.GetRequiredService<IOptions<SampleOptions>>();
    var options = result.Value;

    trivium.AddBot("main", bot =>
    {
#if (UseWebhook)
        bot.UseWebhook(webhook =>
        {
            webhook.Secret = options.WebhookSecret;
            webhook.AckMode = AckMode.AfterProcess;
            webhook.HandlerTimeout = TimeSpan.FromSeconds(10);
        });
#else
        bot.UsePolling();
#endif
        bot.WithToken(options.Token);
        bot.WithUsername(options.Username);
    });
});

#if (UseWebhook)
builder.Services.AddTriviumWebhook();
#endif
builder.Services.AddTriviumHealthChecks();

var app = builder.Build();

#if (UseWebhook)
app.MapGet(
    "/",
    () => Results.Text("Trivium webhook bot. POST Telegram updates to /trivium/bots/{botId}/updates."));
app.MapTriviumWebhook();
app.MapTriviumHealth();
#else
app.MapGet("/", () => Results.Text("Trivium polling bot. Health checks are at /health."));
app.MapHealthChecks("/health");
#endif

await app.RunAsync();
