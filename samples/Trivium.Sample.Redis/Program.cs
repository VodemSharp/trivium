using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Trivium.AspNetCore;
using Trivium.Deduplication;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.RateLimiting;
using Trivium.Sample.Redis.Controllers;
using Trivium.Sample.Redis.Options;
using Trivium.Sample.Redis.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var redis = builder.Configuration.GetConnectionString("redis");

if (string.IsNullOrWhiteSpace(redis))
{
    throw new InvalidOperationException(
        "Set ConnectionStrings:redis before running the Redis sample.");
}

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

builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redis));
builder.Services.AddSingleton(provider =>
{
    var multiplexer = provider.GetRequiredService<IConnectionMultiplexer>();

    return multiplexer.GetDatabase();
});

builder.Services.AddDeduplication<RedisUpdateDeduplicator>();
builder.Services.AddOutboundRateLimiting<RedisOutboundRateLimiter>();
builder.Services.AddScoped<SampleController>();

var app = builder.Build();

app.MapGet(
    "/",
    () => Results.Text(
        "Trivium Redis deduplication sample. POST Telegram updates to /trivium/bots/{botId}/updates."));

app.MapTriviumWebhook();
app.MapTriviumHealth();

await app.RunAsync();
