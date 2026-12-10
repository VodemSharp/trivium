namespace Trivium.Generators.Handlers;

/// <summary>The members of a callback payload and the constructor shape that rebuilds it.</summary>
internal sealed class CallbackDataShape : IEquatable<CallbackDataShape>
{
    internal CallbackDataShape(
        EquatableArray<CallbackDataMemberDeclaration> members,
        bool usesPrimaryConstructor)
    {
        Members = members;
        UsesPrimaryConstructor = usesPrimaryConstructor;
    }

    /// <summary>Gets the serializable members in wire order.</summary>
    internal EquatableArray<CallbackDataMemberDeclaration> Members { get; }

    /// <summary>Gets a value indicating whether the payload is rebuilt through a record primary constructor.</summary>
    internal bool UsesPrimaryConstructor { get; }

    public bool Equals(CallbackDataShape? other)
    {
        return other is not null
            && Members.Equals(other.Members)
            && UsesPrimaryConstructor == other.UsesPrimaryConstructor;
    }

    public override bool Equals(object? obj)
    {
        return obj is CallbackDataShape other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = Members.GetHashCode();

        return (hash * 397) ^ (UsesPrimaryConstructor ? 1 : 0);
    }
}
