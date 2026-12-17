namespace Trivium.Routing.Attributes;

/// <summary>
/// Marks the command routes on a handler method as sending ephemeral messages, so the generated manifest sets
/// <c>BotCommand.IsEphemeral</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CommandEphemeralAttribute : Attribute;
