using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// The base for handler attributes whose routes can appear in the generated command catalog: a message command that
/// carries a template. It adds the catalog metadata to <see cref="TemplateHandlerAttribute"/>; channel posts and guest
/// messages are not advertised, so their attributes stay on the template level.
/// </summary>
public abstract class CommandHandlerAttribute : TemplateHandlerAttribute
{
    /// <summary>Initializes a command attribute for one update kind.</summary>
    /// <param name="kind">The message kind the command arrives as.</param>
    /// <param name="text">The command template, or <see langword="null"/> for the kind's default route.</param>
    protected CommandHandlerAttribute(UpdateKind kind, string? text)
        : base(kind, text)
    {
    }

    /// <summary>Gets the optional description generated command catalogs show.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the order the route is listed in generated catalogs. It does not affect matching or the route identifier.
    /// </summary>
    public int Order { get; init; }

    /// <summary>Gets a value indicating whether generated command catalogs leave the route out.</summary>
    public bool Hidden { get; init; }
}
