namespace Trivium.Generators.Handlers;

/// <summary>The wire shape of one callback-payload member.</summary>
internal enum CallbackDataMemberKind
{
    /// <summary>A UTF-8 string.</summary>
    String,

    /// <summary>A JSON boolean.</summary>
    Boolean,

    /// <summary>A signed 8-bit integer.</summary>
    SByte,

    /// <summary>An unsigned 8-bit integer.</summary>
    Byte,

    /// <summary>A signed 16-bit integer.</summary>
    Int16,

    /// <summary>An unsigned 16-bit integer.</summary>
    UInt16,

    /// <summary>A signed 32-bit integer.</summary>
    Int32,

    /// <summary>An unsigned 32-bit integer.</summary>
    UInt32,

    /// <summary>A signed 64-bit integer.</summary>
    Int64,

    /// <summary>An unsigned 64-bit integer.</summary>
    UInt64,

    /// <summary>An enum, written with its underlying integer type.</summary>
    Enum
}

/// <summary>One serializable member of a <c>[CallbackData]</c> payload, reduced to the facts the emitter needs.</summary>
internal sealed class CallbackDataMemberDeclaration : IEquatable<CallbackDataMemberDeclaration>
{
    internal CallbackDataMemberDeclaration(
        string name,
        string typeName,
        string key,
        CallbackDataMemberKind kind,
        CallbackDataMemberKind underlyingKind,
        bool isNullable)
    {
        Name = name;
        TypeName = typeName;
        Key = key;
        Kind = kind;
        UnderlyingKind = underlyingKind;
        IsNullable = isNullable;
    }

    /// <summary>Gets the payload member name, as the emitter reads it.</summary>
    internal string Name { get; }

    /// <summary>Gets the member type, global-qualified for generated code.</summary>
    internal string TypeName { get; }

    /// <summary>Gets the compact JSON key the wire format uses.</summary>
    internal string Key { get; }

    /// <summary>Gets the member's wire shape.</summary>
    internal CallbackDataMemberKind Kind { get; }

    /// <summary>Gets the integer shape of an enum member, or the member kind itself otherwise.</summary>
    internal CallbackDataMemberKind UnderlyingKind { get; }

    /// <summary>Gets a value indicating whether a reference member may be <see langword="null"/>.</summary>
    internal bool IsNullable { get; }

    public bool Equals(CallbackDataMemberDeclaration? other)
    {
        return other is not null
            && string.Equals(Name, other.Name, StringComparison.Ordinal)
            && string.Equals(TypeName, other.TypeName, StringComparison.Ordinal)
            && string.Equals(Key, other.Key, StringComparison.Ordinal)
            && Kind == other.Kind
            && UnderlyingKind == other.UnderlyingKind
            && IsNullable == other.IsNullable;
    }

    public override bool Equals(object? obj)
    {
        return obj is CallbackDataMemberDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(Name);

        hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(TypeName);
        hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(Key);
        hash = (hash * 397) ^ (int)Kind;
        hash = (hash * 397) ^ (int)UnderlyingKind;
        hash = (hash * 397) ^ (IsNullable ? 1 : 0);

        return hash;
    }
}
