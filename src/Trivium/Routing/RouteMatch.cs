namespace Trivium.Routing;

/// <summary>The outcome of a match: the route, the captures, the argument tail and the step that produced it.</summary>
public sealed class RouteMatch
{
    /// <summary>Initializes a match.</summary>
    /// <param name="route">The matched route.</param>
    /// <param name="arguments">
    /// The text after the template, trimmed and tokenized; empty for callback, exact, default and fallback matches.
    /// </param>
    /// <param name="parameters">The values the template captured, addressable by name.</param>
    /// <param name="quality">Which precedence step produced the match.</param>
    public RouteMatch(
        Route route,
        CommandArguments arguments,
        RouteParameters parameters,
        RouteMatchQuality quality)
    {
        Route = route;
        Arguments = arguments;
        Parameters = parameters;
        Quality = quality;
    }

    /// <summary>Gets the matched route.</summary>
    public Route Route { get; }

    /// <summary>Gets the text after the template, trimmed and tokenized.</summary>
    public CommandArguments Arguments { get; }

    /// <summary>Gets the values the template captured.</summary>
    public RouteParameters Parameters { get; }

    /// <summary>Gets the precedence step that produced the match.</summary>
    public RouteMatchQuality Quality { get; }
}
