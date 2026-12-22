using Trivium.Updates;

namespace Trivium.Routing.Attributes;

/// <summary>
/// The base for handler attributes whose route matches text: literal segments and <c>{name}</c> captures. The
/// convenience attributes in this namespace fix the update kind, which selects the separator (whitespace for message
/// and inline-query kinds, <c>:</c> for callback and widget-query kinds), so applications never spell this type at a
/// usage site.
/// </summary>
/// <remarks>
/// It sits between <see cref="UpdateHandlerAttribute"/> and the kind-specific attributes for the same reason
/// <see cref="TemplateRoute"/> sits between <see cref="Route"/> and the route shapes: only a text route carries a
/// template and can ignore case, and a default route cannot express either. Command metadata uses the separate
/// attributes.
/// </remarks>
public abstract class TemplateHandlerAttribute : UpdateHandlerAttribute
{
    /// <summary>
    /// Gets the route template: whitespace-separated segments for message and inline-query kinds, and
    /// <c>:</c>-separated segments for callback, widget-query and shared-widget-query kinds, each literal text or one
    /// <c>{name}</c> capture. <see langword="null"/> makes the route the default for
    /// <see cref="UpdateHandlerAttribute.Kind"/>.
    /// </summary>
    public string? Text { get; }

    /// <summary>Gets a value indicating whether text matching ignores case.</summary>
    public bool IgnoreCase { get; init; }

    /// <summary>Initializes a templated route for one update kind.</summary>
    /// <param name="kind">The update kind the route matches.</param>
    /// <param name="text">
    /// The route template, or <see langword="null"/> to make the handler the default route for the kind.
    /// </param>
    protected TemplateHandlerAttribute(UpdateKind kind, string? text)
        : base(kind)
    {
        Text = text;
    }
}
