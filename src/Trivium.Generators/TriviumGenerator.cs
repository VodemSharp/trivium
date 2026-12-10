using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Trivium.Generators.Diagnostics;
using Trivium.Generators.Emission;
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

        context.RegisterSourceOutput(
            handlers,
            static (productionContext, handler) => CallbackPayloadValidator.Report(handler, productionContext));

        context.RegisterSourceOutput(
            handlers.Collect(),
            static (productionContext, all) =>
                HandlerShapeValidator.ReportMixedStaticAndInstanceHandlers(all, productionContext));

        context.RegisterSourceOutput(
            handlers.Collect(),
            static (productionContext, all) => RouteConflictValidator.Report(all, productionContext));

        var hasKernel = context.CompilationProvider.Select(
            static (compilation, _) =>
                compilation.GetTypeByMetadataName("Trivium.Routing.TriviumRouteTable") is not null);

        context.RegisterSourceOutput(
            hasKernel.Combine(handlers.Collect()),
            static (productionContext, input) =>
            {
                if (!input.Left)
                {
                    return;
                }

                var source = RouteTableEmitter.Emit(input.Right);

                productionContext.AddSource(RouteTableEmitter.HintName, SourceText.From(source, Encoding.UTF8));
            });
    }
}
