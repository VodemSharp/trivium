using Trivium;
#if (UsePostgres)
using Trivium.Bot.Template.Persistence;
using Trivium.Routing;
#endif
using Trivium.Routing.Attributes;

namespace Trivium.Bot.Template.Controllers;

[BotController]
internal static class CommandController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the bot.")]
    [CommandOrder(1)]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium bot is running.", ct);
    }

    [MessageCommand("/ping")]
    [CommandDescription("Check that the bot is alive.")]
    [CommandOrder(2)]
    public static Task PingAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("pong", ct);
    }

    [MessageCommand("/noop")]
    [CommandDescription("Accept an update without replying.")]
    [CommandOrder(3)]
    public static Task NoopAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }

#if (UsePostgres)
    [MessageCommand("/state")]
    [CommandDescription("Read or save the conversation state: /state [value].")]
    [CommandOrder(4)]
    public static async Task StateAsync(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        var store = ctx.Services.GetRequiredService<ConversationStateStore>();
        var key = ConversationStateKey.CreateFromUpdate(ctx, "default");

        if (!args.IsEmpty)
        {
            var saved = await store.UpsertAsync(key, args.Raw, ct);

            await ctx.ReplyAsync($"Saved conversation state version {saved.Version}.", ct);

            return;
        }

        var state = await store.GetAsync(key, ct);
        var reply = state is null
            ? "No conversation state is stored yet."
            : $"Conversation state version {state.Version}: {state.Payload}";

        await ctx.ReplyAsync(reply, ct);
    }

    [MessageCommand("/clear")]
    [CommandDescription("Delete the stored conversation state.")]
    [CommandOrder(5)]
    public static async Task ClearAsync(TriviumContext ctx, CancellationToken ct)
    {
        var store = ctx.Services.GetRequiredService<ConversationStateStore>();
        var key = ConversationStateKey.CreateFromUpdate(ctx, "default");
        var deleted = await store.DeleteAsync(key, ct);

        await ctx.ReplyAsync(
            deleted ? "Conversation state cleared." : "No conversation state to clear.",
            ct);
    }
#endif
}
