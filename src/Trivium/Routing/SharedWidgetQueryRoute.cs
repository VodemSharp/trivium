using Trivium.Exceptions;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A shared-widget-query route: the query data, matched as <c>:</c>-separated segments that must all be consumed.
/// </summary>
public sealed class SharedWidgetQueryRoute : TemplateRoute
{
    internal override UpdateKind? RouteKind => UpdateKind.SharedWidgetQuery;

    /// <summary>Initializes a shared-widget-query route.</summary>
    /// <param name="text">
    /// The template: <c>:</c>-separated segments, each literal text or one <c>{name}</c> capture, with at least one
    /// literal segment.
    /// </param>
    /// <param name="ignoreCase">
    /// Whether text matching uses ordinal case-insensitive comparison. The default is ordinal case-sensitive.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumRoutingException">The template is not a valid shared-widget-query template.</exception>
    public SharedWidgetQueryRoute(string text, bool ignoreCase = false)
        : base(text, ignoreCase, isColonSeparated: true)
    {
    }
}
