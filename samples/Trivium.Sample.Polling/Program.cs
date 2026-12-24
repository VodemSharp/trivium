using Microsoft.Extensions.Options;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Sample.Polling.Controllers;
using Trivium.Sample.Polling.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.Token),
        "Telegram:Token is required.")
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.Username),
        "Telegram:Username is required.")
    .Validate(
        static options => options.OwnerUserId > 0,
        "Telegram:OwnerUserId must be positive.")
    .ValidateOnStart();

builder.Services.AddTrivium<TriviumApplication>((trivium, provider) =>
{
    var optionsAccessor = provider.GetRequiredService<IOptions<SampleOptions>>();
    var options = optionsAccessor.Value;

    trivium.AddBot("main", bot => bot
        .UsePolling()
        .WithToken(options.Token)
        .WithUsername(options.Username));
});

builder.Services.AddScoped<AdminController>();
builder.Services.AddScoped<CommandController>();

var host = builder.Build();

await host.RunAsync();
