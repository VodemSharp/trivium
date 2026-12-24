using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Sample.Checkout.Controllers;
using Trivium.Sample.Checkout.Options;
using Trivium.Sample.Checkout.Persistence.Repositories;
using Trivium.Sample.Checkout.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<SampleOptions>()
    .Bind(builder.Configuration.GetSection(SampleOptions.SectionName))
    .Validate(
        static options => !string.IsNullOrWhiteSpace(options.Token),
        "Telegram:Token is required.")
    .ValidateOnStart();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ConversationStateRepository>();
builder.Services.AddSingleton<PassTierRepository>();
builder.Services.AddSingleton<MessageCleanupService>();

builder.Services.AddTrivium<TriviumApplication>((trivium, provider) =>
{
    var optionsAccessor = provider.GetRequiredService<IOptions<SampleOptions>>();
    var options = optionsAccessor.Value;

    trivium.AddBot("main", bot =>
    {
        bot.UsePolling()
            .WithToken(options.Token);

        if (options.UseTestEnvironment)
        {
            bot.UseTestEnvironment();
        }
    });
});

builder.Services.TryAddScoped<PassController>();

var host = builder.Build();

await host.RunAsync();
