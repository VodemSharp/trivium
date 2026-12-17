namespace Trivium.Routing.Attributes;

/// <summary>
/// Sets the order of the command routes on a handler method in generated command manifests. Ordering does not affect
/// matching or route identifiers.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CommandOrderAttribute : Attribute
{
    /// <summary>Gets the manifest order.</summary>
    public int Order { get; }

    /// <summary>Initializes the manifest order.</summary>
    /// <param name="order">The manifest order.</param>
    public CommandOrderAttribute(int order)
    {
        Order = order;
    }
}
