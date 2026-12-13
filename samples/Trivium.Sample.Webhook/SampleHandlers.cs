using Trivium.Routing.Attributes;

namespace Trivium.Sample.Webhook;

[BotController]
internal static class SampleHandlers
{
    [MessageCommand("/start", Description = "Start the sample bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium webhook sample is running.", ct);
    }

    [MessageCommand("/ping", Description = "Check that the bot is alive.")]
    public static Task PingAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("pong", ct);
    }

    [MessageCommand("/noop", Description = "Accept an update without replying.")]
    public static Task NoopAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}
