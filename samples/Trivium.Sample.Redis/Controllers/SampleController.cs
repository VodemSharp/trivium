using Trivium.Routing.Attributes;

namespace Trivium.Sample.Redis.Controllers;

[BotController]
internal sealed class SampleController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the Redis deduplication sample bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium Redis deduplication sample is running.", ct);
    }

    [MessageCommand("/noop")]
    [CommandDescription("Accept an update without replying; useful for duplicate-delivery checks.")]
    public static Task NoopAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }
}
