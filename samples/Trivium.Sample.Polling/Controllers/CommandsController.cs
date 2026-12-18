using System.Globalization;
using Trivium.Routing;
using Trivium.Routing.Attributes;

namespace Trivium.Sample.Polling.Controllers;

[BotController]
internal static class CommandsController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the polling sample bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync(
            "Trivium polling sample is running. Commands: /start, /echo, /repeat, /admin.",
            ct);
    }

    [MessageCommand("/echo")]
    [CommandDescription("Echo the remaining text: /echo <text>.")]
    public static Task EchoAsync(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        return args.IsEmpty
            ? ctx.ReplyAsync("Usage: /echo <text>", ct)
            : ctx.ReplyAsync(args.Raw, ct);
    }

    [MessageCommand("/repeat {count}")]
    [CommandDescription("Repeat a message: /repeat <1-5> <message>.")]
    public static Task RepeatAsync(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        if (!ctx.Parameters.TryGet("count", out var rawCount) ||
            !int.TryParse(rawCount, NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) ||
            count is < 1 or > 5 ||
            args.IsEmpty)
        {
            return ctx.ReplyAsync("Usage: /repeat <1-5> <message>", ct);
        }

        var message = string.Join(" ", args.Values);
        var reply = string.Join("\n", Enumerable.Repeat(message, count));

        return ctx.ReplyAsync(reply, ct);
    }
}
