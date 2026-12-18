using Trivium.Routing;
using Trivium.Routing.Attributes;

namespace Trivium.Sample.MultiBot.Controllers;

[BotController]
[Bot("support")]
internal static class SupportController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the support bot.")]
    [CommandOrder(1)]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Support bot ready. Use /ticket <message> or /help.", ct);
    }

    [MessageCommand("/ticket")]
    [CommandDescription("Open a support ticket: /ticket <message>.")]
    [CommandOrder(2)]
    public static Task TicketAsync(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        return args.IsEmpty
            ? ctx.ReplyAsync("Usage: /ticket <message>", ct)
            : ctx.ReplyAsync($"Support ticket opened: {args.Raw}", ct);
    }
}
