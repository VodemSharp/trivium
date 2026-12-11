namespace Trivium.Generators.Handlers;

/// <summary>The metadata an attribute carries for one route: its template and catalog facts.</summary>
internal sealed class RouteMetadata : IEquatable<RouteMetadata>
{
    internal RouteMetadata(string? text, string? description, int order, bool ignoreCase, bool hidden)
    {
        Text = text;
        Description = description;
        Order = order;
        IgnoreCase = ignoreCase;
        Hidden = hidden;
    }

    internal string? Text { get; }

    internal string? Description { get; }

    internal int Order { get; }

    internal bool IgnoreCase { get; }

    internal bool Hidden { get; }

    /// <summary>Gets a value indicating whether the route sets any command-catalog metadata.</summary>
    internal bool HasCatalogMetadata => Description is not null || Order != 0 || Hidden;

    public bool Equals(RouteMetadata? other)
    {
        return other is not null
            && string.Equals(Text, other.Text, StringComparison.Ordinal)
            && string.Equals(Description, other.Description, StringComparison.Ordinal)
            && Order == other.Order
            && IgnoreCase == other.IgnoreCase
            && Hidden == other.Hidden;
    }

    public override bool Equals(object? obj)
    {
        return obj is RouteMetadata other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = Text is null ? 0 : StringComparer.Ordinal.GetHashCode(Text);

        hash = (hash * 397) ^ (Description is null ? 0 : StringComparer.Ordinal.GetHashCode(Description));
        hash = (hash * 397) ^ Order;
        hash = (hash * 397) ^ (IgnoreCase ? 1 : 0);
        hash = (hash * 397) ^ (Hidden ? 1 : 0);

        return hash;
    }
}
