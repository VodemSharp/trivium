using Microsoft.Extensions.Options;
using Npgsql;
using Trivium.AspNetCore;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Sample.Postgres.Options;
using Trivium.Sample.Postgres.Persistence;
using Trivium.Sample.Postgres.Persistence.Repositories;

if (args.Contains("--migrate", StringComparer.Ordinal))
{
    Environment.ExitCode = await MigrationCommand.RunAsync(args);

    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var postgres = builder.Configuration.GetConnectionString("trivium");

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
builder.Services.AddSingleton(TimeProvider.System);

if (!string.IsNullOrWhiteSpace(postgres))
{
    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(postgres));
    builder.Services.AddSingleton<ConversationStateRepository>();
}

var app = builder.Build();

app.MapGet(
    "/",
    () => Results.Text("Trivium PostgreSQL sample. POST Telegram updates to /trivium/bots/{botId}/updates."));

app.MapTriviumWebhook();
app.MapTriviumHealth();

await app.RunAsync();
