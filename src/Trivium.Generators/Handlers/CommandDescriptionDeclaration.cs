using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>One command description declaration on a handler method.</summary>
internal sealed class CommandDescriptionDeclaration : IEquatable<CommandDescriptionDeclaration>
{
    internal string Description { get; }
    internal string? Language { get; }
    internal Location Location { get; }

    internal CommandDescriptionDeclaration(string description, string? language, Location location)
    {
        Description = description;
        Language = language;
        Location = location;
    }

    public bool Equals(CommandDescriptionDeclaration? other)
    {
        return other is not null
            && string.Equals(Description, other.Description, StringComparison.Ordinal)
            && string.Equals(Language, other.Language, StringComparison.Ordinal)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is CommandDescriptionDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(Description);

        hash = (hash * 397) ^ (Language is null ? 0 : StringComparer.Ordinal.GetHashCode(Language));

        return (hash * 397) ^ Location.GetHashCode();
    }
}
