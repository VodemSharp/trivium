namespace Trivium.Routing.Attributes;

/// <summary>
/// Marks a partial record or class as a typed callback payload. The source generator emits the compact encoder and
/// decoder for it, so the callback data round-trips without reflection.
/// </summary>
/// <remarks>
/// Raw string callback routes remain first-class for small or static keyboards; this attribute is for payloads that
/// carry structured data and need a stable wire format. <see cref="Version"/> is the payload's schema version: additive
/// changes need no bump, while an incompatible change bumps it so data written by older builds fails as
/// <c>UnsupportedVersion</c> instead of decoding into the wrong shape. Wire keys derive from member names, so renaming a
/// member changes its key unless the member declares <c>JsonPropertyName</c>; bump the version when that break is not
/// acceptable.
/// </remarks>
// The generator recognizes this attribute by metadata name in HandlerModelFactory; MetadataTests keeps the name in
// step with the kernel.
[AttributeUsage(AttributeTargets.Class)]
public sealed class CallbackDataAttribute : Attribute
{
    /// <summary>
    /// Gets the wire-format version of the payload. The default is 1; versions are append-only, so a bump makes data
    /// written by older builds fail instead of decoding.
    /// </summary>
    public int Version { get; init; } = 1;
}
