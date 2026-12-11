using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Diagnostics;

/// <summary>
/// A handler and the shape diagnostics reported for it. An empty set means the generated invoker can call the method
/// directly; any diagnostic means the build fails instead.
/// </summary>
internal sealed class HandlerShapeValidation
{
    internal HandlerShapeValidation(HandlerDeclaration handler, ImmutableArray<Diagnostic> diagnostics)
    {
        Handler = handler;
        Diagnostics = diagnostics;
    }

    /// <summary>Gets the validated handler.</summary>
    internal HandlerDeclaration Handler { get; }

    /// <summary>Gets the diagnostics reported for the handler.</summary>
    internal ImmutableArray<Diagnostic> Diagnostics { get; }

    /// <summary>Gets a value indicating whether the handler can be invoked.</summary>
    internal bool IsValid => Diagnostics.IsEmpty;
}
