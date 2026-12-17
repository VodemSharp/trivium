using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>The command metadata declared on a handler method by the granular command attributes.</summary>
internal sealed class CommandMetadataDeclaration : IEquatable<CommandMetadataDeclaration>
{
    internal EquatableArray<CommandDescriptionDeclaration> Descriptions { get; }
    internal int? Order { get; }
    internal bool Hidden { get; }
    internal CommandScopeDeclaration? Scope { get; }
    internal bool Ephemeral { get; }
    internal Location? Location { get; }

    internal bool HasAny => Descriptions.Count > 0
        || Order is not null
        || Hidden
        || Scope is not null
        || Ephemeral;

    internal CommandMetadataDeclaration(
        EquatableArray<CommandDescriptionDeclaration> descriptions,
        int? order,
        bool hidden,
        CommandScopeDeclaration? scope,
        bool ephemeral,
        Location? location)
    {
        Descriptions = descriptions;
        Order = order;
        Hidden = hidden;
        Scope = scope;
        Ephemeral = ephemeral;
        Location = location;
    }

    public bool Equals(CommandMetadataDeclaration? other)
    {
        return other is not null
            && Descriptions.Equals(other.Descriptions)
            && Order == other.Order
            && Hidden == other.Hidden
            && Equals(Scope, other.Scope)
            && Ephemeral == other.Ephemeral
            && Equals(Location, other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is CommandMetadataDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = Descriptions.GetHashCode();

        hash = (hash * 397) ^ (Order ?? int.MinValue);
        hash = (hash * 397) ^ (Hidden ? 1 : 0);
        hash = (hash * 397) ^ (Scope?.GetHashCode() ?? 0);
        hash = (hash * 397) ^ (Ephemeral ? 1 : 0);

        return (hash * 397) ^ (Location?.GetHashCode() ?? 0);
    }
}
