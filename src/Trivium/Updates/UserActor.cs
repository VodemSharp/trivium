using System.Globalization;
using Telegram.Bot.Types;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Updates;

/// <summary>
/// A user who caused an update.
/// </summary>
public sealed class UserActor : Actor
{
    internal UserActor(UserId userId, User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        if (userId.Value != user.Id)
        {
            throw new MalformedUpdateException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The user actor id {userId.Value} does not match the payload id {user.Id}."));
        }

        UserId = userId;
        User = user;
    }

    /// <inheritdoc />
    public override ActorKind Kind => ActorKind.User;

    /// <summary>Gets the acting user's identifier.</summary>
    public UserId UserId { get; }

    /// <summary>Gets the acting user, including whether it is a bot and its language code.</summary>
    public User User { get; }
}
