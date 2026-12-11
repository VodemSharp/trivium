using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>One bot name applied to a handler, with the attribute location the generator validates.</summary>
internal sealed class BotDeclaration : IEquatable<BotDeclaration>
{
    internal BotDeclaration(string name, Location location)
    {
        Name = name;
        Location = location;
    }

    /// <summary>Gets the bot name.</summary>
    internal string Name { get; }

    /// <summary>Gets the attribute location, used for diagnostics.</summary>
    internal Location Location { get; }

    public bool Equals(BotDeclaration? other)
    {
        return other is not null
            && string.Equals(Name, other.Name, StringComparison.Ordinal)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is BotDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(Name);

        return (hash * 397) ^ Location.GetHashCode();
    }
}
