using Microsoft.Extensions.DependencyInjection;

namespace Trivium.Routing.Attributes;

/// <summary>
/// Declares the container lifetime of a controller that has instance handlers.
/// </summary>
/// <remarks>
/// Use it only on a class marked <see cref="BotControllerAttribute"/> whose handlers are instance methods; a controller
/// with only static handlers is never registered, so a lifetime would not apply. Without the attribute the controller is
/// registered as <see cref="ServiceLifetime.Scoped"/>.
/// </remarks>
// The generator recognizes this attribute by metadata name in ControllerModelFactory; MetadataTests keeps the name in
// step with the kernel.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ControllerLifetimeAttribute : Attribute
{
    /// <summary>Initializes the attribute.</summary>
    /// <param name="lifetime">The lifetime the generator registers the controller with.</param>
    public ControllerLifetimeAttribute(ServiceLifetime lifetime)
    {
        Lifetime = lifetime;
    }

    /// <summary>Gets the lifetime the generator registers the controller with.</summary>
    public ServiceLifetime Lifetime { get; }
}
