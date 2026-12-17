using Telegram.Bot.Types.Enums;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Narrows the command routes on a handler method to one Telegram command scope type. Without this attribute the
/// command is included in every scope configured with <c>WithCommandSync</c>. Specific chat and member identifiers come
/// from those configured scopes at runtime; the attribute carries only the scope type.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CommandScopeAttribute : Attribute
{
    /// <summary>Gets the Telegram command scope type.</summary>
    public BotCommandScopeType Scope { get; }

    /// <summary>Initializes the command scope metadata.</summary>
    /// <param name="scope">The Telegram command scope type.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="scope"/> is not a defined <see cref="BotCommandScopeType"/>.
    /// </exception>
    public CommandScopeAttribute(BotCommandScopeType scope)
    {
        if (!Enum.IsDefined(scope))
        {
            throw new ArgumentOutOfRangeException(nameof(scope), scope, "The command scope is not defined.");
        }

        Scope = scope;
    }
}
