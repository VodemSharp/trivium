namespace Trivium.Routing.Attributes;

/// <summary>
/// Marks a partial record or class as a typed callback payload. The source generator emits the compact encoder and
/// decoder for it, so the callback data round-trips without reflection.
/// </summary>
/// <remarks>
/// Raw string callback routes remain first-class for small or static keyboards; this attribute is for payloads that
/// carry structured data and need a stable wire format.
/// </remarks>
// The generator recognizes this attribute by metadata name in HandlerModelFactory; MetadataTests keeps the name in
// step with the kernel.
[AttributeUsage(AttributeTargets.Class)]
public sealed class CallbackDataAttribute : Attribute;
