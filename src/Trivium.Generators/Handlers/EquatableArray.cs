using System.Collections.Immutable;

namespace Trivium.Generators.Handlers;

/// <summary>
/// An immutable array with value equality, so an incremental pipeline can cache the model it belongs to.
/// </summary>
/// <typeparam name="T">The element type, which must define value equality.</typeparam>
internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>
    where T : IEquatable<T>
{
    internal EquatableArray(ImmutableArray<T> items)
    {
        Items = items;
    }

    internal ImmutableArray<T> Items
    {
        get
        {
            return field.IsDefault ? [] : field;
        }
    }

    internal int Count
    {
        get
        {
            return Items.Length;
        }
    }

    public bool Equals(EquatableArray<T> other)
    {
        return Items.SequenceEqual(other.Items);
    }

    public override bool Equals(object? obj)
    {
        return obj is EquatableArray<T> other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Items.Aggregate(17, static (hash, item) => hash * 31 + item.GetHashCode());
    }
}
