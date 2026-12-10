using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>Why a <c>[CallbackData]</c> type cannot carry a generated codec, in the order the generator reports it.</summary>
internal enum CallbackDataDefect
{
    /// <summary>The type is a valid callback payload.</summary>
    None,

    /// <summary>The generated codec adds members, so the type must be partial.</summary>
    NotPartial,

    /// <summary>A static type cannot be serialized per instance.</summary>
    Static,

    /// <summary>An abstract type cannot be constructed when decoding.</summary>
    Abstract,

    /// <summary>An open generic type cannot be described by one codec.</summary>
    Generic,

    /// <summary>Generated code cannot name the type.</summary>
    Inaccessible,

    /// <summary>The codec has no constructor shape to build the payload with.</summary>
    NoUsableConstructor,

    /// <summary>A member cannot be written to or read from the wire format.</summary>
    UnsupportedMember,

    /// <summary>The declared wire-format version is not a positive schema version.</summary>
    InvalidVersion
}

/// <summary>A class or record marked <c>[CallbackData]</c>, reduced to the facts the shape validator needs.</summary>
internal sealed class CallbackDataDeclaration : IEquatable<CallbackDataDeclaration>
{
    internal CallbackDataDeclaration(
        string typeName,
        CallbackDataDefect defect,
        string? detail,
        int version,
        EquatableArray<CallbackDataMemberDeclaration> members,
        Location location)
    {
        TypeName = typeName;
        Defect = defect;
        Detail = detail;
        Version = version;
        Members = members;
        Location = location;
    }

    /// <summary>Gets the payload type, as written in diagnostics.</summary>
    internal string TypeName { get; }

    /// <summary>Gets the reason the type cannot carry a codec, or <see cref="CallbackDataDefect.None"/>.</summary>
    internal CallbackDataDefect Defect { get; }

    /// <summary>Gets the member-specific part of an <see cref="CallbackDataDefect.UnsupportedMember"/> reason.</summary>
    internal string? Detail { get; }

    /// <summary>Gets the wire-format version the payload declares.</summary>
    internal int Version { get; }

    /// <summary>Gets the serializable members in wire order.</summary>
    internal EquatableArray<CallbackDataMemberDeclaration> Members { get; }

    /// <summary>Gets the attribute location, used for diagnostics.</summary>
    internal Location Location { get; }

    public bool Equals(CallbackDataDeclaration? other)
    {
        return other is not null
            && string.Equals(TypeName, other.TypeName, StringComparison.Ordinal)
            && Defect == other.Defect
            && string.Equals(Detail, other.Detail, StringComparison.Ordinal)
            && Version == other.Version
            && Members.Equals(other.Members)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is CallbackDataDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(TypeName);

        hash = (hash * 397) ^ (int)Defect;
        hash = (hash * 397) ^ (Detail is null ? 0 : StringComparer.Ordinal.GetHashCode(Detail));
        hash = (hash * 397) ^ Version;
        hash = (hash * 397) ^ Members.GetHashCode();
        hash = (hash * 397) ^ Location.GetHashCode();

        return hash;
    }
}
