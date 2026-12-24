using Microsoft.Extensions.Options;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Sample.MultiBot.Controllers;
using Trivium.Sample.MultiBot.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.SupportBot.Token),
        "Telegram:SupportBot:Token is required.")
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.SupportBot.Username),
        "Telegram:SupportBot:Username is required.")
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.ShopBot.Token),
        "Telegram:ShopBot:Token is required.")
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.ShopBot.Username),
        "Telegram:ShopBot:Username is required.")
    .ValidateOnStart();

builder.Services.AddTrivium<TriviumApplication>((trivium, provider) =>
{
    var optionsAccessor = provider.GetRequiredService<IOptions<SampleOptions>>();
    var options = optionsAccessor.Value;

    trivium.AddBot("support", bot => bot
        .UsePolling()
        .WithToken(options.SupportBot.Token)
        .WithUsername(options.SupportBot.Username)
        .WithCommandSync(CommandSyncMode.MissingOnly));

    trivium.AddBot("shop", bot => bot
        .UsePolling()
        .WithToken(options.ShopBot.Token)
        .WithUsername(options.ShopBot.Username)
        .WithCommandSync(CommandSyncMode.MissingOnly));
});

builder.Services.AddScoped<SupportController>();
builder.Services.AddScoped<ShopController>();
builder.Services.AddScoped<SharedController>();

var host = builder.Build();

await host.RunAsync();
