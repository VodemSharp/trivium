namespace Trivium.Routing;

/// <summary>The outcome of a match: the route, the captures, the argument tail and the step that produced it.</summary>
public sealed class RouteMatch
{
    /// <summary>Gets the matched route.</summary>
    public Route Route { get; }

    /// <summary>Gets the text after the template, trimmed and tokenized.</summary>
    public CommandArguments Arguments { get; }

    /// <summary>Gets the values the template captured.</summary>
    public RouteParameters Parameters { get; }

    /// <summary>Gets the precedence step that produced the match.</summary>
    public RouteMatchQuality Quality { get; }

    /// <summary>Initializes a match.</summary>
    /// <param name="route">The matched route.</param>
    /// <param name="arguments">
    /// The text after the template, trimmed and tokenized; empty for callback, widget query, exact, default and fallback
    /// matches.
    /// </param>
    /// <param name="parameters">The values the template captured, addressable by name.</param>
    /// <param name="quality">Which precedence step produced the match.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="route"/>, <paramref name="arguments"/> or <paramref name="parameters"/> is
    /// <see langword="null"/>.
    /// </exception>
    public RouteMatch(
        Route route,
        CommandArguments arguments,
        RouteParameters parameters,
        RouteMatchQuality quality)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(arguments);
        ArgumentNullException.ThrowIfNull(parameters);

        Route = route;
        Arguments = arguments;
        Parameters = parameters;
        Quality = quality;
    }
}
