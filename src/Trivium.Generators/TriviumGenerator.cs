using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using Trivium.Generators.Diagnostics;
using Trivium.Generators.Emission;
using Trivium.Generators.Handlers;

namespace Trivium.Generators;

/// <summary>
/// Entry point for the Trivium generator. It discovers the attribute-first handlers, validates their shape and
/// controllers, and emits the route table, service map, callback-data codec, handler invoker, command manifest,
/// allowed-update set and the application composition the host consumes.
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
            .Select(static (handler, _) =>
                handler ?? throw new InvalidOperationException("A null handler model reached the generator pipeline."));

        var controllers = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is TypeDeclarationSyntax { AttributeLists.Count: > 0 },
                static (syntaxContext, ct) => ControllerModelFactory.Create(syntaxContext, ct))
            .Where(static controller => controller is not null)
            .Select(static (controller, _) =>
                controller ?? throw new InvalidOperationException(
                    "A null controller model reached the generator pipeline."));

        var callbackData = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is TypeDeclarationSyntax { AttributeLists.Count: > 0 },
                static (syntaxContext, ct) => CallbackDataModelFactory.Create(syntaxContext, ct))
            .Where(static type => type is not null)
            .Select(static (type, _) =>
                type ?? throw new InvalidOperationException(
                    "A null callback-data model reached the generator pipeline."));

        var handlerValidation = handlers.Select(
            static (handler, _) => HandlerShapeValidator.Validate(handler));

        context.RegisterSourceOutput(
            handlerValidation,
            static (productionContext, validation) =>
            {
                foreach (var diagnostic in validation.Diagnostics)
                {
                    productionContext.ReportDiagnostic(diagnostic);
                }
            });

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

        var hasHosting = context.CompilationProvider.Select(
            static (compilation, _) =>
                compilation.GetTypeByMetadataName("Trivium.Hosting.ITriviumApplication") is not null);

        var payloads = callbackData
            .Collect()
            .Select(static (types, _) => CallbackDataValidator.SelectValid(types));

        context.RegisterSourceOutput(
            callbackData.Collect(),
            static (productionContext, types) => CallbackDataValidator.Report(types, productionContext));

        context.RegisterSourceOutput(
            payloads.Combine(hasKernel),
            static (productionContext, input) =>
            {
                if (!input.Right || input.Left.Length == 0)
                {
                    return;
                }

                var serializer = CallbackDataSerializerEmitter.Emit(input.Left);

                productionContext.AddSource(
                    CallbackDataSerializerEmitter.HintName,
                    SourceText.From(serializer, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            hasKernel.Combine(handlers.Collect()),
            static (productionContext, input) =>
            {
                if (!input.Left)
                {
                    return;
                }

                var routeTable = RouteTableEmitter.Emit(input.Right);

                productionContext.AddSource(RouteTableEmitter.HintName, SourceText.From(routeTable, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            hasKernel.Combine(handlers.Collect()),
            static (productionContext, input) =>
            {
                if (!input.Left)
                {
                    return;
                }

                var manifest = CommandManifestEmitter.Emit(input.Right);

                productionContext.AddSource(CommandManifestEmitter.HintName, SourceText.From(manifest, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            hasKernel.Combine(hasHosting),
            static (productionContext, input) =>
            {
                if (!input.Left || !input.Right)
                {
                    return;
                }

                var application = ApplicationEmitter.Emit();

                productionContext.AddSource(
                    ApplicationEmitter.HintName,
                    SourceText.From(application, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            hasKernel.Combine(handlers.Collect()),
            static (productionContext, input) =>
            {
                if (!input.Left)
                {
                    return;
                }

                var allowedUpdates = AllowedUpdateSetEmitter.Emit(input.Right);

                productionContext.AddSource(
                    AllowedUpdateSetEmitter.HintName,
                    SourceText.From(allowedUpdates, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            handlerValidation.Collect().Combine(payloads).Combine(hasKernel),
            static (productionContext, input) =>
            {
                if (!input.Right)
                {
                    return;
                }

                var invoker = HandlerInvokerEmitter.Emit(input.Left.Left, input.Left.Right);

                productionContext.AddSource(HandlerInvokerEmitter.HintName, SourceText.From(invoker, Encoding.UTF8));
            });

        context.RegisterSourceOutput(
            controllers.Collect().Combine(handlers.Collect()).Combine(hasKernel),
            static (productionContext, input) =>
            {
                var controllers = input.Left.Left;
                var handlers = input.Left.Right;
                var registered = ControllerValidator.Report(controllers, handlers, productionContext);

                if (!input.Right)
                {
                    return;
                }

                var serviceMap = ServiceMapEmitter.Emit(registered);

                productionContext.AddSource(ServiceMapEmitter.HintName, SourceText.From(serviceMap, Encoding.UTF8));
            });
    }
}
