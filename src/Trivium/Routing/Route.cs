using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A route descriptor: the data the matcher compares against, and nothing else. A table holds one of three shapes — a
/// <see cref="TemplateRoute"/> that matches text, a <see cref="DefaultRoute"/> that matches its kind alone, or a
/// <see cref="FallbackRoute"/> that catches every kind. Handlers are bound separately in an invoker keyed by
/// <see cref="Id"/>, so the table stays inspectable data rather than a second authoring model.
/// </summary>
public abstract class Route
{
    internal abstract UpdateKind? RouteKind { get; }

    /// <summary>Gets the identifier assigned when the route joined its table.</summary>
    public RouteId Id { get; internal set; }

    /// <summary>Gets the optional name diagnostics and generated manifests use for the route.</summary>
    public string? Name { get; init; }

    /// <summary>
    /// Gets the bots this route serves, or an empty list when it serves every bot. Names match the names the
    /// application registers bots under.
    /// </summary>
    public IReadOnlyList<string> Bots { get; init; } = [];

    /// <summary>Gets the optional tags generated manifests and diagnostics can group routes by.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>
    /// Gets the guards attached to this route by handler or controller attributes, evaluated after the global guards.
    /// </summary>
    public IReadOnlyList<IUpdateGuard> Guards { get; init; } = [];

    private protected Route()
    {
    }

    /// <summary>Gets a value indicating whether this route applies to the given bot.</summary>
    /// <param name="botName">The bot name, or <see langword="null"/> when the caller has none.</param>
    internal bool AppliesTo(string? botName)
    {
        if (Bots.Count == 0)
        {
            return true;
        }

        if (botName is null)
        {
            return false;
        }

        for (var index = 0; index < Bots.Count; index++)
        {
            if (string.Equals(Bots[index], botName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets a value indicating whether two routes can serve the same bot.</summary>
    internal bool SharesScopeWith(Route other)
    {
        if (Bots.Count == 0 || other.Bots.Count == 0)
        {
            return true;
        }

        return Bots.Any(
            left => other.Bots.Any(right => string.Equals(left, right, StringComparison.Ordinal)));
    }

    internal static void EnsureKindIsKnown(UpdateKind kind)
    {
        if (kind == UpdateKind.Unknown)
        {
            throw new TriviumRoutingException(
                "A route cannot target UpdateKind.Unknown; the fallback route matches every update.");
        }
    }
}
