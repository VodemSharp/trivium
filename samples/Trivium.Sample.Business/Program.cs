using Microsoft.Extensions.Options;
using Trivium.AspNetCore;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Sample.Business.Options;
using Trivium.Sample.Business.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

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
builder.Services.AddSingleton<BusinessConnectionState>();

var app = builder.Build();

app.MapGet(
    "/",
    () => Results.Text("Trivium business sample. POST Telegram updates to /trivium/bots/{botId}/updates."));

app.MapTriviumWebhook();
app.MapTriviumHealth();

await app.RunAsync();
