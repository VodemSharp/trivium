namespace Trivium.Routing;

/// <summary>How a route matched the update text, in the order the matcher tries them.</summary>
public enum RouteMatchQuality
{
    /// <summary>The text equals the route's literal exactly.</summary>
    Exact,

    /// <summary>The text starts with the route's literal at a word boundary; the remainder are arguments.</summary>
    Prefix,

    /// <summary>The route claims its update kind without looking at text.</summary>
    Default,

    /// <summary>The route is the table's fallback and matches any kind.</summary>
    Fallback
}
