using Trivium.Exceptions;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A callback-query route: the callback data, matched as <c>:</c>-separated segments that must all be consumed.
/// </summary>
public sealed class CallbackQueryRoute : TemplateRoute
{
    /// <summary>Initializes a callback-query route.</summary>
    /// <param name="text">
    /// The template: <c>:</c>-separated segments, each literal text or one <c>{name}</c> capture, with at least one
    /// literal segment.
    /// </param>
    /// <param name="ignoreCase">
    /// Whether text matching uses ordinal case-insensitive comparison. The default is ordinal case-sensitive.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumRoutingException">The template is not a valid callback-query template.</exception>
    public CallbackQueryRoute(string text, bool ignoreCase = false)
        : base(text, ignoreCase, isColonSeparated: true)
    {
    }

    internal override UpdateKind? RouteKind => UpdateKind.CallbackQuery;
}
