using System.Globalization;
using Trivium.Routing.Attributes;
using Trivium.Sample.Postgres.Attributes;
using Trivium.Sample.Postgres.Models;
using Trivium.Sample.Postgres.Persistence;

namespace Trivium.Sample.Postgres.Controllers;

[BotController]
internal static class PersistenceController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the PostgreSQL sample bot.")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Trivium PostgreSQL sample is running.", ct);
    }

    [MessageCommand("/noop")]
    [CommandDescription("Accept an update without replying.")]
    public static Task NoopAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }

    [MessageCommand("/begin")]
    [CommandDescription("Create the onboarding flow state.")]
    public static async Task BeginAsync(TriviumContext ctx, CancellationToken ct)
    {
        var repository = ctx.Services.GetRequiredService<ConversationStateRepository>();

        var key = ConversationStateKey.FromUpdate(ctx, ConversationStateName.Onboarding);
        var state = await repository.UpsertAsync(key, new FlowState(1, FlowStatus.Started), ct);

        await ctx.ReplyAsync(
            string.Create(CultureInfo.InvariantCulture, $"Onboarding flow started at version {state.Version}."),
            ct);
    }

    [MessageCommand("/continue")]
    [CommandDescription("Advance the guarded onboarding flow.")]
    [RequireState(ConversationStateName.OnboardingName)]
    public static async Task ContinueAsync(TriviumContext ctx, CancellationToken ct)
    {
        var repository = ctx.Services.GetRequiredService<ConversationStateRepository>();
        var key = ConversationStateKey.FromUpdate(ctx, ConversationStateName.Onboarding);
        var state = await repository.GetAsync(key, ct);

        if (state is null)
        {
            await ctx.ReplyAsync("The onboarding flow was not found.", ct);

            return;
        }

        var next = new FlowState(state.Payload.Step + 1, FlowStatus.Continued);
        var updated = await repository.UpsertAsync(key, next, ct);

        await ctx.ReplyAsync(
            string.Create(
                CultureInfo.InvariantCulture,
                $"Onboarding flow step {updated.Payload.Step} at version {updated.Version}."),
            ct);
    }

    [MessageCommand("/cancel")]
    [CommandDescription("Delete the onboarding flow state.")]
    public static async Task CancelAsync(TriviumContext ctx, CancellationToken ct)
    {
        var repository = ctx.Services.GetRequiredService<ConversationStateRepository>();

        var key = ConversationStateKey.FromUpdate(ctx, ConversationStateName.Onboarding);
        var deleted = await repository.DeleteAsync(key, ct);

        await ctx.ReplyAsync(
            deleted ? "Onboarding flow cancelled." : "No onboarding flow to cancel.",
            ct);
    }

    [MessageCommand("/profile")]
    [CommandDescription("Save a user-global flow with chat_id zero.")]
    public static async Task ProfileAsync(TriviumContext ctx, CancellationToken ct)
    {
        var repository = ctx.Services.GetRequiredService<ConversationStateRepository>();

        var key = ConversationStateKey.FromUpdate(ctx, ConversationStateName.Profile, userGlobal: true);
        var state = await repository.UpsertAsync(key, new FlowState(1, FlowStatus.Profile), ct);

        await ctx.ReplyAsync(
            string.Create(CultureInfo.InvariantCulture, $"Profile flow stored at version {state.Version}."),
            ct);
    }
}
