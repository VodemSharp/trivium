namespace Trivium.Routing.Attributes;

/// <summary>
/// Groups the handlers of a class under one name, so group guards and middleware registered with
/// <c>AddGroup("admin")</c> apply to them and the generated command catalog can report the group.
/// </summary>
/// <remarks>
/// The group is compile-time composition, not a runtime object, and it never rewrites route text: a
/// <c>/ban</c> template in an <c>admin</c> group stays <c>/ban</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Class)]
public sealed class CommandGroupAttribute : Attribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="name">The group name, the same name <c>AddGroup</c> uses.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="name"/> is <see langword="null"/>.
    /// </exception>
    public CommandGroupAttribute(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        Name = name;
    }

    /// <summary>Gets the group name.</summary>
    public string Name { get; }
}
