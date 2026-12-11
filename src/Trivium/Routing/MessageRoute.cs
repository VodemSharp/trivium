using System.Globalization;
using Trivium.Exceptions;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A message route: the text of a message update, matched as whitespace-separated segments.
/// </summary>
public sealed class MessageRoute : TemplateRoute
{
    /// <summary>Initializes a message route.</summary>
    /// <param name="kind">The message kind the route matches.</param>
    /// <param name="text">
    /// The template: whitespace-separated segments, each literal text or one <c>{name}</c> capture, with at least one
    /// literal segment.
    /// </param>
    /// <param name="ignoreCase">
    /// Whether text matching uses ordinal case-insensitive comparison. The default is ordinal case-sensitive.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumRoutingException">The arguments cannot describe a message route.</exception>
    public MessageRoute(UpdateKind kind, string text, bool ignoreCase = false)
        : base(text, ignoreCase, isColonSeparated: false)
    {
        EnsureKind(kind);

        Kind = kind;
    }

    /// <summary>Gets the message kind the route matches.</summary>
    public UpdateKind Kind { get; }

    /// <summary>Gets the optional description generated command catalogs show.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the order the route is listed in generated catalogs. It does not affect matching or the route identifier.
    /// </summary>
    public int Order { get; init; }

    /// <summary>Gets a value indicating whether generated command catalogs leave the route out.</summary>
    public bool Hidden { get; init; }

    internal override UpdateKind? RouteKind => Kind;

    private static void EnsureKind(UpdateKind kind)
    {
        EnsureKindIsKnown(kind);

        if (!kind.IsMessageKind())
        {
            throw new TriviumRoutingException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"'{kind}' carries no message, so it cannot be the kind of a message route."));
        }
    }
}
