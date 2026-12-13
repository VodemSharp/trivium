using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Trivium.AspNetCore;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Sample.Webhook;

var builder = WebApplication.CreateBuilder(args);

var token = builder.Configuration["Telegram:Token"] ?? SampleDefaults.Token;
var secret = builder.Configuration["Telegram:WebhookSecret"] ?? SampleDefaults.Secret;
var username = builder.Configuration["Telegram:Username"] ?? SampleDefaults.Username;
var webhookUrl = builder.Configuration["Telegram:WebhookUrl"];

if (!builder.Environment.IsDevelopment() &&
    (token == SampleDefaults.Token || secret == SampleDefaults.Secret))
{
    throw new InvalidOperationException(
        "Set Telegram:Token and Telegram:WebhookSecret before running the sample outside Development.");
}

builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(trivium =>
{
    trivium.AddBot("main", bot =>
    {
        bot.UseWebhook(options =>
        {
            options.Secret = secret;
            options.AckMode = AckMode.AfterProcess;
            options.ConcurrencyLimit = 4;
            options.HandlerTimeout = TimeSpan.FromSeconds(10);
        });

        if (!string.IsNullOrWhiteSpace(webhookUrl))
        {
            bot.UseWebhookManagement(options =>
            {
                options.Url = webhookUrl;
                options.DeleteOnShutdown = true;
            });
        }

        bot.WithToken(token);
        bot.WithUsername(username);
    });
});

builder.Services.AddTriviumWebhook();
builder.Services.AddTriviumHealthChecks();

var app = builder.Build();

app.MapGet("/", () => Results.Text("Trivium webhook sample. POST Telegram updates to /trivium/bots/{botId}/updates."));
app.MapTriviumWebhook();
app.MapHealthChecks("/health");

app.Run();
