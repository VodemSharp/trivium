using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>Why a controller with instance handlers cannot be registered, in the order the generator reports it.</summary>
internal enum ControllerDefect
{
    /// <summary>The controller can be registered.</summary>
    None,

    /// <summary>An abstract class cannot be constructed.</summary>
    Abstract,

    /// <summary>An open generic type cannot be resolved through its concrete handler type.</summary>
    Generic,

    /// <summary>Generated code cannot name the controller.</summary>
    Inaccessible
}

/// <summary>A class carrying <c>[BotController]</c>, <c>[ControllerLifetime]</c> or both, reduced to plain facts.</summary>
internal sealed class ControllerDeclaration : IEquatable<ControllerDeclaration>
{
    internal ControllerDeclaration(
        string typeName,
        bool hasMarker,
        ServiceLifetime? lifetime,
        ControllerDefect defect,
        Location? markerLocation,
        Location? lifetimeLocation)
    {
        TypeName = typeName;
        HasMarker = hasMarker;
        Lifetime = lifetime;
        Defect = defect;
        MarkerLocation = markerLocation;
        LifetimeLocation = lifetimeLocation;
    }

    /// <summary>Gets the controller type, as written in diagnostics and generated code.</summary>
    internal string TypeName { get; }

    /// <summary>Gets a value indicating whether the class carries <c>[BotController]</c>.</summary>
    internal bool HasMarker { get; }

    /// <summary>Gets the declared lifetime, or <see langword="null"/> when the attribute is absent.</summary>
    internal ServiceLifetime? Lifetime { get; }

    /// <summary>Gets the reason the controller cannot be registered, or <see cref="ControllerDefect.None"/>.</summary>
    internal ControllerDefect Defect { get; }

    /// <summary>Gets the marker location, or <see langword="null"/> when the attribute is absent.</summary>
    internal Location? MarkerLocation { get; }

    /// <summary>Gets the lifetime attribute location, or <see langword="null"/> when the attribute is absent.</summary>
    internal Location? LifetimeLocation { get; }

    public bool Equals(ControllerDeclaration? other)
    {
        return other is not null
            && string.Equals(TypeName, other.TypeName, StringComparison.Ordinal)
            && HasMarker == other.HasMarker
            && Lifetime == other.Lifetime
            && Defect == other.Defect
            && Equals(MarkerLocation, other.MarkerLocation)
            && Equals(LifetimeLocation, other.LifetimeLocation);
    }

    public override bool Equals(object? obj)
    {
        return obj is ControllerDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(TypeName);

        hash = (hash * 397) ^ (HasMarker ? 1 : 0);
        hash = (hash * 397) ^ (Lifetime.HasValue ? (int)Lifetime.Value : -1);
        hash = (hash * 397) ^ (int)Defect;
        hash = (hash * 397) ^ (MarkerLocation?.GetHashCode() ?? 0);
        hash = (hash * 397) ^ (LifetimeLocation?.GetHashCode() ?? 0);

        return hash;
    }
}
