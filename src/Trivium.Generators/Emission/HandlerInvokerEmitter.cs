using System.Collections.Immutable;
using System.Globalization;
using Trivium.Generators.Diagnostics;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the invoker that switches on the route identifier and calls each handler directly. Routes keep the table's
/// order, so a route identifier selects the same handler in both files.
/// </summary>
internal static class HandlerInvokerEmitter
{
    internal const string HintName = "TriviumHandlerInvoker.g.cs";

    internal static string Emit(ImmutableArray<HandlerShapeValidation> validations)
    {
        var invalid = new HashSet<HandlerDeclaration>(
            validations
                .Where(static validation => !validation.IsValid)
                .Select(static validation => validation.Handler));

        var routes = RouteSorter.Sort([.. validations.Select(static validation => validation.Handler)]);
        var hasInvocableRoute = routes.Any(route => !invalid.Contains(route.Handler));

        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The invoker generated from the attribute-first handlers.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal sealed class TriviumHandlerInvoker : global::Trivium.Dispatch.IHandlerInvoker");
        file.AppendLine("{");

        AppendCanInvoke(file, routes);
        file.AppendLine();
        AppendInvoke(file, routes, invalid, hasInvocableRoute);

        file.AppendLine("}");

        return file.Build();
    }

    private static void AppendCanInvoke(GeneratedFile file, ImmutableArray<RouteEntry> routes)
    {
        file.AppendLine(
            "    public bool CanInvoke(global::Trivium.Identifiers.RouteId routeId)");
        file.AppendLine("    {");
        file.AppendLine("        switch (routeId.Value)");
        file.AppendLine("        {");

        for (var index = 0; index < routes.Length; index++)
        {
            file.Append("            case ");
            file.Append(index.ToString(CultureInfo.InvariantCulture));
            file.AppendLine(":");
        }

        if (routes.Length > 0)
        {
            file.AppendLine("                return true;");
            file.AppendLine();
        }

        file.AppendLine("            default:");
        file.AppendLine("                return false;");
        file.AppendLine("        }");
        file.AppendLine("    }");
    }

    private static void AppendInvoke(
        GeneratedFile file,
        ImmutableArray<RouteEntry> routes,
        HashSet<HandlerDeclaration> invalid,
        bool hasInvocableRoute)
    {
        file.Append("    public ");

        if (hasInvocableRoute)
        {
            file.Append("async ");
        }

        file.AppendLine("global::System.Threading.Tasks.ValueTask InvokeAsync(");
        file.AppendLine("        global::Trivium.Identifiers.RouteId routeId,");
        file.AppendLine("        global::Trivium.TriviumContext ctx,");
        file.AppendLine("        global::System.Threading.CancellationToken ct)");
        file.AppendLine("    {");
        file.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(ctx);");
        file.AppendLine();
        file.AppendLine("        switch (routeId.Value)");
        file.AppendLine("        {");

        for (var index = 0; index < routes.Length; index++)
        {
            var route = routes[index];

            AppendCase(file, route, index, !invalid.Contains(route.Handler));
            file.AppendLine();
        }

        file.AppendLine("            default:");
        file.AppendLine("            {");
        AppendInvocationThrow(file, "$\"Route {routeId.Value} has no handler.\"");
        file.AppendLine("            }");
        file.AppendLine("        }");
        file.AppendLine("    }");
    }

    private static void AppendCase(
        GeneratedFile file,
        RouteEntry route,
        int index,
        bool isValid)
    {
        file.Append("            case ");
        file.Append(index.ToString(CultureInfo.InvariantCulture));
        file.AppendLine(":");
        file.AppendLine("            {");

        if (!isValid || !CanBindArguments(route))
        {
            AppendInvocationThrow(
                file,
                "$\"Route " + index.ToString(CultureInfo.InvariantCulture) + " has no invocable handler.\"");
            file.AppendLine("            }");

            return;
        }

        AppendUpdatePayload(file, route);

        if (!route.Handler.IsStatic)
        {
            file.AppendLine(
                "                var handler = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions");
            file.Append("                    .GetRequiredService<global::");
            file.Append(route.Handler.ContainingType);
            file.AppendLine(">(ctx.Services);");
        }

        file.Append("                var task = ");

        if (!route.Handler.IsStatic)
        {
            file.Append("handler.");
        }
        else
        {
            file.Append("global::");
            file.Append(route.Handler.ContainingType);
            file.Append(".");
        }

        file.Append(route.Handler.MethodName);
        file.Append("(");
        AppendArguments(file, route);
        file.AppendLine(");");
        file.AppendLine();
        file.AppendLine("                await task;");
        file.AppendLine("                return;");
        file.AppendLine("            }");
    }

    private static void AppendInvocationThrow(GeneratedFile file, string messageExpression)
    {
        file.AppendLine("                throw new global::Trivium.Exceptions.TriviumInvocationException(");
        file.AppendLine("                    global::System.String.Create(");
        file.AppendLine("                        global::System.Globalization.CultureInfo.InvariantCulture,");
        file.Append("                        ");
        file.Append(messageExpression);
        file.AppendLine("));");
    }

    private static bool CanBindArguments(RouteEntry route)
    {
        return route.Handler.Parameters.Items.All(parameter => parameter.Slot switch
        {
            ParameterSlot.Unsupported => false,
            ParameterSlot.Payload => route.Route.Kind?.GetUpdatePropertyName() is not null,
            _ => true
        });
    }

    private static void AppendUpdatePayload(GeneratedFile file, RouteEntry route)
    {
        if (!route.Handler.Parameters.Items.Any(static parameter => parameter.Slot == ParameterSlot.Payload))
        {
            return;
        }

        var property = route.Route.Kind?.GetUpdatePropertyName()
            ?? throw new InvalidOperationException(
                $"Handler {route.Handler.Name} declares a payload parameter without an update payload property.");

        file.Append("                var updatePayload = ctx.Envelope.Update.");
        file.Append(property);
        file.AppendLine();
        file.AppendLine("                    ?? throw new global::Trivium.Exceptions.TriviumInvocationException(");
        file.Append("                        \"The update does not carry the ");
        file.Append(property);
        file.AppendLine(" payload.\");");
        file.AppendLine();
    }

    private static void AppendArguments(GeneratedFile file, RouteEntry route)
    {
        var parameters = route.Handler.Parameters.Items;

        for (var index = 0; index < parameters.Length; index++)
        {
            if (index > 0)
            {
                file.Append(", ");
            }

            file.Append(GetArgument(route, parameters[index]));
        }
    }

    private static string GetArgument(RouteEntry route, ParameterDeclaration parameter)
    {
        return parameter.Slot switch
        {
            ParameterSlot.Context => "ctx",
            ParameterSlot.CancellationToken => "ct",
            ParameterSlot.Arguments => "ctx.Arguments",
            ParameterSlot.Payload => "updatePayload",
            ParameterSlot.Unsupported => throw new InvalidOperationException(
                $"Handler {route.Handler.Name} has an unsupported parameter slot '{parameter.Slot}'."),
            _ => throw new InvalidOperationException(
                $"Handler {route.Handler.Name} has an unknown parameter slot '{parameter.Slot}'.")
        };
    }
}
