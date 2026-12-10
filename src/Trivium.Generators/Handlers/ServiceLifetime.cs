namespace Trivium.Generators.Handlers;

/// <summary>
/// The generator's copy of <c>Microsoft.Extensions.DependencyInjection.ServiceLifetime</c>, so the emitted registration
/// picks the same lifetime the author declared without referencing the container from the generator. The values and
/// their order mirror the container's enum.
/// </summary>
/// <remarks>MetadataTests keeps the values in step with the kernel attribute's type.</remarks>
internal enum ServiceLifetime
{
    /// <summary>One controller for the application.</summary>
    Singleton,

    /// <summary>One controller per update scope.</summary>
    Scoped,

    /// <summary>A new controller per resolution.</summary>
    Transient
}
