namespace Trivium.Routing.Attributes;

/// <summary>
/// Marks a class as a bot controller: a group of route handlers the source generator discovers.
/// </summary>
/// <remarks>
/// Every class that declares route handlers carries the attribute, whether its handlers are static or instance. A
/// controller with instance handlers is registered in the application's container with the lifetime
/// <see cref="ControllerLifetimeAttribute"/> declares, scoped by default; a controller with only static handlers is
/// called directly and needs no instance.
/// </remarks>
// The generator recognizes this attribute by metadata name in ControllerModelFactory; MetadataTests keeps the name in
// step with the kernel.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class BotControllerAttribute : Attribute;
