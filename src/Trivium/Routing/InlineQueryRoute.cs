using Trivium.Exceptions;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// An inline-query route: the query text, matched as whitespace-separated segments.
/// </summary>
public sealed class InlineQueryRoute : TemplateRoute
{
    /// <summary>Initializes an inline-query route.</summary>
    /// <param name="text">
    /// The template: whitespace-separated segments, each literal text or one <c>{name}</c> capture, with at least one
    /// literal segment.
    /// </param>
    /// <param name="ignoreCase">
    /// Whether text matching uses ordinal case-insensitive comparison. The default is ordinal case-sensitive.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumRoutingException">The template is not a valid inline-query template.</exception>
    public InlineQueryRoute(string text, bool ignoreCase = false)
        : base(text, ignoreCase, isColonSeparated: false)
    {
    }

    internal override UpdateKind? RouteKind => UpdateKind.InlineQuery;
}
