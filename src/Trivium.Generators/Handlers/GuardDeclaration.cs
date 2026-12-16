namespace Trivium.Generators.Handlers;

/// <summary>One guard attribute attached to a handler or its controller, as a C# construction expression.</summary>
internal sealed class GuardDeclaration : IEquatable<GuardDeclaration>
{
    internal string Expression { get; }

    internal GuardDeclaration(string expression)
    {
        Expression = expression;
    }

    public bool Equals(GuardDeclaration? other)
    {
        return other is not null
            && string.Equals(Expression, other.Expression, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj)
    {
        return obj is GuardDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        return StringComparer.Ordinal.GetHashCode(Expression);
    }
}
