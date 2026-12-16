using System.Globalization;
using Trivium.Dispatch;
using Trivium.Sample.Postgres.Models;
using Trivium.Sample.Postgres.Persistence;
using Trivium.Updates;

namespace Trivium.Sample.Postgres.Attributes;

/// <summary>
/// Denies a route until the named conversation flow exists for the update's bot, user and chat. The attribute is an
/// ordinary <see cref="IUpdateGuard"/>; the generator attaches it to the route as a route guard.
/// </summary>
/// <param name="stateKey">The flow name to require.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequireStateAttribute(string stateKey) : Attribute, IUpdateGuard
{
    private readonly ConversationStateName _stateName = new(stateKey);

    /// <inheritdoc />
    public async ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        var repository = ctx.Services.GetRequiredService<ConversationStateRepository>();

        if (ctx.Envelope.Actor is not UserActor)
        {
            return GuardResult.Deny("Conversation state requires a user actor.");
        }

        var key = ConversationStateKey.FromUpdate(ctx, _stateName);

        var exists = await repository.ExistsAsync(key, ct);

        return exists
            ? GuardResult.Allow
            : GuardResult.Deny(string.Create(
                CultureInfo.InvariantCulture,
                $"Conversation state '{_stateName.Value}' does not exist."));
    }
}
