using Trivium.Routing.Attributes;

namespace Trivium.Sample.Redis.Controllers;

[BotController]
internal static class SampleController
{
    [MessageCommand("/start", Description = "Start the Redis deduplication sample bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium Redis deduplication sample is running.", ct);
    }

    [MessageCommand("/noop", Description = "Accept an update without replying; useful for duplicate-delivery checks.")]
    public static Task NoopAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}
