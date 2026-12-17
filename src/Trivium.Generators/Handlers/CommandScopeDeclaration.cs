using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>One command scope declaration on a handler method.</summary>
internal sealed class CommandScopeDeclaration : IEquatable<CommandScopeDeclaration>
{
    /// <summary>Gets the Telegram scope enum member name, or <see langword="null"/> when the value is not defined.</summary>
    internal string? Name { get; }

    internal Location Location { get; }

    internal CommandScopeDeclaration(string? name, Location location)
    {
        Name = name;
        Location = location;
    }

    public bool Equals(CommandScopeDeclaration? other)
    {
        return other is not null
            && string.Equals(Name, other.Name, StringComparison.Ordinal)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is CommandScopeDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = Name is null ? 0 : StringComparer.Ordinal.GetHashCode(Name);

        return (hash * 397) ^ Location.GetHashCode();
    }
}
