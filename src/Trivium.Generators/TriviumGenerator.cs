using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Trivium.Generators.Diagnostics;
using Trivium.Generators.Handlers;

namespace Trivium.Generators;

/// <summary>
/// Entry point for the Trivium generator. It discovers the attribute-first handlers and validates their shape; route
/// table, invoker, DI and callback-data generation land later in M2.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class TriviumGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var handlers = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is MethodDeclarationSyntax { AttributeLists.Count: > 0 }
                    or LocalFunctionStatementSyntax { AttributeLists.Count: > 0 },
                static (syntaxContext, ct) => HandlerModelFactory.Create(syntaxContext, ct))
            .Where(static handler => handler is not null)
            .Select(static (handler, _) => handler!);

        context.RegisterSourceOutput(
            handlers,
            static (productionContext, handler) => HandlerShapeValidator.Report(handler, productionContext));
    }
}
