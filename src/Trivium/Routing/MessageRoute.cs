using System.Globalization;
using Trivium.Exceptions;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A message route: the text or caption of a message update, matched as whitespace-separated segments.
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
    /// <param name="textSource">Where the route looks for the message's text.</param>
    /// <exception cref="TriviumRoutingException">The arguments cannot describe a message route.</exception>
    public MessageRoute(
        UpdateKind kind,
        string text,
        bool ignoreCase = false,
        RouteTextSource textSource = RouteTextSource.Text)
        : base(text, ignoreCase, colonSeparated: false)
    {
        EnsureKind(kind);

        Kind = kind;
        TextSource = textSource;
    }

    /// <summary>Gets the message kind the route matches.</summary>
    public UpdateKind Kind { get; }

    /// <summary>Gets where the route looks for a message's text.</summary>
    public RouteTextSource TextSource { get; }

    internal override UpdateKind? RouteKind => Kind;

    internal static bool IsMessageKind(UpdateKind kind)
    {
        return kind switch
        {
            UpdateKind.Message
                or UpdateKind.EditedMessage
                or UpdateKind.ChannelPost
                or UpdateKind.EditedChannelPost
                or UpdateKind.BusinessMessage
                or UpdateKind.EditedBusinessMessage
                or UpdateKind.GuestMessage => true,
            _ => false
        };
    }

    private static void EnsureKind(UpdateKind kind)
    {
        EnsureKindIsKnown(kind);

        if (!IsMessageKind(kind))
        {
            throw new TriviumRoutingException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"'{kind}' carries no message, so it cannot be the kind of a message route."));
        }
    }
}
