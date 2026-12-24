using Trivium.Routing.Attributes;

namespace Trivium.Sample.Webhook.Controllers;

[BotController]
internal sealed class SampleController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the sample bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium webhook sample is running.", ct);
    }

    [MessageCommand("/ping")]
    [CommandDescription("Check that the bot is alive.")]
    public static Task PingAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("pong", ct);
    }

    [MessageCommand("/noop")]
    [CommandDescription("Accept an update without replying.")]
    public static Task NoopAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}
