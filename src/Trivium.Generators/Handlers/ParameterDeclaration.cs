using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>The slot a handler parameter fills in the closed signature set.</summary>
internal enum ParameterSlot
{
    /// <summary>The type is not part of the closed set.</summary>
    Unsupported,

    /// <summary>A <c>TriviumContext</c>.</summary>
    Context,

    /// <summary>A <see cref="System.Threading.CancellationToken"/>.</summary>
    CancellationToken,

    /// <summary>The parsed text tail, <c>CommandArguments</c>.</summary>
    Arguments,

    /// <summary>A partial payload type marked with <c>[CallbackData]</c>.</summary>
    CallbackData,

    /// <summary>The typed Telegram payload of the update kind.</summary>
    Payload
}

/// <summary>One handler parameter, reduced to the facts the validator needs.</summary>
internal sealed class ParameterDeclaration : IEquatable<ParameterDeclaration>
{
    internal ParameterDeclaration(
        string name,
        string typeName,
        ParameterSlot slot,
        bool isByValue,
        bool matchesEveryRoutePayload,
        Location location)
    {
        Name = name;
        TypeName = typeName;
        Slot = slot;
        IsByValue = isByValue;
        MatchesEveryRoutePayload = matchesEveryRoutePayload;
        Location = location;
    }

    /// <summary>Gets the parameter name.</summary>
    internal string Name { get; }

    /// <summary>Gets the parameter type, as written in diagnostics.</summary>
    internal string TypeName { get; }

    /// <summary>Gets the slot the parameter fills.</summary>
    internal ParameterSlot Slot { get; }

    /// <summary>Gets a value indicating whether the parameter is passed by value and is not a <c>params</c> array.</summary>
    internal bool IsByValue { get; }

    /// <summary>Gets a value indicating whether a payload parameter is the payload type of every route.</summary>
    internal bool MatchesEveryRoutePayload { get; }

    /// <summary>Gets the parameter location, used for diagnostics.</summary>
    internal Location Location { get; }

    public bool Equals(ParameterDeclaration? other)
    {
        return other is not null
            && string.Equals(Name, other.Name, StringComparison.Ordinal)
            && string.Equals(TypeName, other.TypeName, StringComparison.Ordinal)
            && Slot == other.Slot
            && IsByValue == other.IsByValue
            && MatchesEveryRoutePayload == other.MatchesEveryRoutePayload
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is ParameterDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(Name);

        hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(TypeName);
        hash = (hash * 397) ^ (int)Slot;
        hash = (hash * 397) ^ (IsByValue ? 1 : 0);
        hash = (hash * 397) ^ (MatchesEveryRoutePayload ? 1 : 0);
        hash = (hash * 397) ^ Location.GetHashCode();

        return hash;
    }
}
