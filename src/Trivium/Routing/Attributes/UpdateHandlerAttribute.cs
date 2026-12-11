using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares that a method handles an update. The source generator reads the attribute at build time; the dispatch path
/// never reflects over it.
/// </summary>
/// <remarks>
/// Without a kind the method becomes the catch-all route, which answers any update no other route matched. With a kind
/// it becomes the default route for that kind. A route that matches text derives from
/// <see cref="TemplateHandlerAttribute"/> instead, which adds the template and case sensitivity. Command-like message
/// attributes derive <see cref="CommandHandlerAttribute"/>, which adds the catalog metadata. The convenience attributes
/// in this namespace fix a kind and are the preferred spelling. The type is unsealed so that hierarchy can exist; it is
/// not an extension point for applications.
/// </remarks>
// The generator recognizes this hierarchy by metadata name and mirrors the member names (Description, Order, Hidden,
// IgnoreCase) in Trivium.Generators/Handlers; MetadataTests keeps them in step.
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class UpdateHandlerAttribute : Attribute
{
    /// <summary>Initializes the catch-all route, which answers any update no other route matched.</summary>
    public UpdateHandlerAttribute()
    {
    }

    /// <summary>Initializes the default route for one update kind.</summary>
    /// <param name="kind">The update kind the route matches.</param>
    public UpdateHandlerAttribute(UpdateKind kind)
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets the update kind the route matches, or <see langword="null"/> when the route is the catch-all.
    /// </summary>
    public UpdateKind? Kind { get; }
}
