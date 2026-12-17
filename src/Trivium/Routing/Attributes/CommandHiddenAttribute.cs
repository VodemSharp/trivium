namespace Trivium.Routing.Attributes;

/// <summary>
/// Keeps the command routes on a handler method out of generated command manifests. Hidden commands need no
/// <see cref="CommandDescriptionAttribute"/> and are never sent to <c>SetMyCommands</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CommandHiddenAttribute : Attribute;
