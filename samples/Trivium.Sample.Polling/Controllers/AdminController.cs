using Trivium.Routing.Attributes;
using Trivium.Sample.Polling.Attributes;

namespace Trivium.Sample.Polling.Controllers;

[BotController]
[CommandGroup("admin")]
[OwnerOnly]
internal static class AdminController
{
    [MessageCommand("/admin")]
    [CommandDescription("Show the guarded admin panel.")]
    public static Task PanelAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Admin group: only the configured owner sees this reply.", ct);
    }

    [MessageCommand("/status")]
    [CommandDescription("Show the polling bot identity.")]
    public static Task StatusAsync(TriviumContext ctx, CancellationToken ct)
    {
        var botInfo = ctx.BotInfo;
        var name = botInfo?.Name ?? "unknown";
        var username = botInfo?.Username ?? "unknown";

        return ctx.ReplyAsync($"Bot {name} (@{username}) is polling with Trivium.", ct);
    }
}
