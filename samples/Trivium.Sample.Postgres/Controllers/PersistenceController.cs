using System.Globalization;
using Trivium.Routing.Attributes;
using Trivium.Sample.Postgres.Attributes;
using Trivium.Sample.Postgres.Enums;
using Trivium.Sample.Postgres.Persistence.Models;
using Trivium.Sample.Postgres.Persistence.Repositories;
using Trivium.Sample.Postgres.ValueObjects;

namespace Trivium.Sample.Postgres.Controllers;

[BotController]
internal sealed partial class PersistenceController(
    ConversationStateRepository repository,
    ILogger<PersistenceController> logger)
{
    [MessageCommand("/start")]
    [CommandDescription("Start the PostgreSQL sample bot.")]
    public Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(StartAsync));

        return ctx.ReplyAsync("Trivium PostgreSQL sample is running.", ct);
    }

    [MessageCommand("/noop")]
    [CommandDescription("Accept an update without replying.")]
    public Task NoopAsync(CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(NoopAsync));

        ct.ThrowIfCancellationRequested();

        return Task.CompletedTask;
    }

    [MessageCommand("/begin")]
    [CommandDescription("Create the onboarding flow state.")]
    public async Task BeginAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(BeginAsync));

        var key = ConversationStateKey.CreateFromUpdate(ctx.Envelope, ConversationStateName.Onboarding);
        var state = await repository.UpsertAsync(key, new FlowState(1, FlowStatus.Started), ct);

        await ctx.ReplyAsync(
            string.Create(CultureInfo.InvariantCulture, $"Onboarding flow started at version {state.Version}."),
            ct);
    }

    [MessageCommand("/continue")]
    [CommandDescription("Advance the guarded onboarding flow.")]
    [RequireState(ConversationStateName.OnboardingName)]
    public async Task ContinueAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ContinueAsync));

        var key = ConversationStateKey.CreateFromUpdate(ctx.Envelope, ConversationStateName.Onboarding);
        var state = await repository.FindAsync(key, ct);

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
    public async Task CancelAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(CancelAsync));

        var key = ConversationStateKey.CreateFromUpdate(ctx.Envelope, ConversationStateName.Onboarding);
        var deleted = await repository.DeleteAsync(key, ct);

        await ctx.ReplyAsync(
            deleted ? "Onboarding flow cancelled." : "No onboarding flow to cancel.",
            ct);
    }

    [MessageCommand("/profile")]
    [CommandDescription("Save a user-global flow with chat_id zero.")]
    public async Task ProfileAsync(TriviumContext ctx, CancellationToken ct)
    {
        LogHandlerInvoked(logger, nameof(ProfileAsync));

        var key = ConversationStateKey.CreateFromUpdate(ctx.Envelope, ConversationStateName.Profile, userGlobal: true);
        var state = await repository.UpsertAsync(key, new FlowState(1, FlowStatus.Profile), ct);

        await ctx.ReplyAsync(
            string.Create(CultureInfo.InvariantCulture, $"Profile flow stored at version {state.Version}."),
            ct);
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "PersistenceHandlerInvoked",
        Level = LogLevel.Debug,
        Message = "Persistence handler {Handler} invoked.")]
    private static partial void LogHandlerInvoked(ILogger logger, string handler);
}
