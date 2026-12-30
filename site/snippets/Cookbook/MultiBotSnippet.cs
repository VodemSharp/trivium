using Microsoft.Extensions.DependencyInjection;
using Trivium.Generated;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Routing;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

[BotController]
[Bot("support")]
internal static class SupportController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the support bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Support bot ready.", ct);
    }

    [MessageCommand("/ticket")]
    [CommandDescription("Open a support ticket: /ticket <message>.")]
    public static Task OpenTicketAsync(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        return args.IsEmpty
            ? ctx.ReplyAsync("Usage: /ticket <message>", ct)
            : ctx.ReplyAsync($"Ticket opened: {args.Raw}", ct);
    }
}

[BotController]
[Bot("shop")]
internal static class ShopController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the shop bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Shop bot ready.", ct);
    }

    [MessageCommand("/catalog")]
    [CommandDescription("List the sample catalog.")]
    public static Task ShowCatalogAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Catalog: sample widget, sample gadget.", ct);
    }
}

[BotController]
internal static class SharedHelpController
{
    [MessageCommand("/help")]
    [CommandDescription("Show help for the current bot.")]
    public static Task ShowHelpAsync(TriviumContext ctx, CancellationToken ct)
    {
        var username = ctx.BotInfo?.Username ?? "unknown";

        return ctx.ReplyAsync($"Help for @{username}: /start, /help.", ct);
    }
}

internal static class MultiBotRegistration
{
    public static void Register(IServiceCollection services, string supportToken, string shopToken)
    {
        services.AddTrivium<TriviumApplication>(trivium =>
        {
            trivium.AddBot("support", bot => bot
                .UsePolling()
                .WithToken(supportToken)
                .WithUsername("docs_support_bot")
                .WithCommandSync(CommandSyncMode.MissingOnly));

            trivium.AddBot("shop", bot => bot
                .UseWebhook(options => options.Secret = "shop-webhook-secret")
                .WithToken(shopToken)
                .WithUsername("docs_shop_bot"));
        });
    }
}
