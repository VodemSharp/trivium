namespace Trivium.Generators.Routing;

/// <summary>One position in a route template: a literal to compare, or a capture.</summary>
internal readonly struct RouteTemplateSegment
{
    internal RouteTemplateSegment(string? literal)
    {
        Literal = literal;
    }

    /// <summary>Gets the literal text, or <see langword="null"/> when the segment captures.</summary>
    internal string? Literal { get; }

    /// <summary>Gets a value indicating whether this segment captures.</summary>
    internal bool IsParameter
    {
        get
        {
            return Literal is null;
        }
    }

    /// <summary>Gets a value indicating whether this segment compares literal text.</summary>
    internal bool IsLiteral
    {
        get
        {
            return Literal is not null;
        }
    }
}
