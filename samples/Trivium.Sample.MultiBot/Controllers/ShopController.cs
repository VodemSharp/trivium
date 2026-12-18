using Trivium.Routing.Attributes;

namespace Trivium.Sample.MultiBot.Controllers;

[BotController]
[Bot("shop")]
internal static class ShopController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the shop bot.")]
    [CommandOrder(1)]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Shop bot ready. Browse /catalog or /help.", ct);
    }

    [MessageCommand("/catalog")]
    [CommandDescription("List the sample catalog.")]
    [CommandOrder(2)]
    public static Task CatalogAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Catalog: sample widget, sample gadget.", ct);
    }
}
