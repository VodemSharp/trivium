namespace Trivium.Routing;

/// <summary>One position in a route template: a literal to compare, or a parameter to capture.</summary>
/// <param name="Literal">The literal text when this segment is a literal; otherwise <see langword="null"/>.</param>
/// <param name="Parameter">The capture name when this segment is a parameter; otherwise <see langword="null"/>.</param>
internal readonly record struct RouteSegment(string? Literal, string? Parameter)
{
    /// <summary>Gets a value indicating whether this segment captures.</summary>
    public bool IsParameter => Parameter is not null;

    /// <summary>Gets a value indicating whether this segment compares literal text.</summary>
    public bool IsLiteral => Literal is not null;
}
