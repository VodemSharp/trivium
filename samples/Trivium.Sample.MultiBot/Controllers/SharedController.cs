using Trivium.Routing.Attributes;

namespace Trivium.Sample.MultiBot.Controllers;

[BotController]
internal static class SharedController
{
    [MessageCommand("/help")]
    [CommandDescription("Show the commands for this bot.")]
    [CommandOrder(3)]
    public static Task HelpAsync(TriviumContext ctx, CancellationToken ct)
    {
        var botInfo = ctx.BotInfo;
        var name = botInfo?.Name ?? "unknown";
        var username = botInfo?.Username ?? "unknown";
        var reply = name switch
        {
            "support" => $"Support bot (@{username}): /start, /ticket <message>, /help.",
            "shop" => $"Shop bot (@{username}): /start, /catalog, /help.",
            _ => $"Bot @{username}: /help."
        };

        return ctx.ReplyAsync(reply, ct);
    }
}
