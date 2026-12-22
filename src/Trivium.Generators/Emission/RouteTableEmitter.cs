using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>Emits the generated route table provider from the discovered handlers.</summary>
internal static class RouteTableEmitter
{
    internal const string HintName = "TriviumRouteTable.g.cs";

    internal static string Emit(ImmutableArray<HandlerDeclaration> handlers)
    {
        var routes = RouteSorter.Sort(handlers);
        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The route table generated from the attribute-first handlers.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal sealed class TriviumRouteTableProvider");
        file.AppendLine("{");
        file.AppendLine("    private TriviumRouteTableProvider()");
        file.AppendLine("    {");
        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine("    internal static global::Trivium.Routing.TriviumRouteTable Create()");
        file.AppendLine("    {");
        file.AppendLine("        return global::Trivium.Routing.TriviumRouteTable.Create(");
        file.AppendLine("        [");

        foreach (var entry in routes)
        {
            AppendRoute(file, entry);
        }

        file.AppendLine("        ]);");
        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }

    private static void AppendRoute(GeneratedFile file, RouteEntry entry)
    {
        file.Append("            ");
        file.Append(CreateRouteExpression(entry.Route));
        file.AppendLine();
        file.AppendLine("            {");
        file.Append("                Name = ");
        file.Append(SymbolDisplay.FormatLiteral(entry.Handler.Name, quote: true));
        file.AppendLine(",");

        if (entry.Handler.Bots.Count > 0)
        {
            file.Append("                Bots = [");

            for (var index = 0; index < entry.Handler.Bots.Count; index++)
            {
                if (index > 0)
                {
                    file.Append(", ");
                }

                file.Append(SymbolDisplay.FormatLiteral(entry.Handler.Bots.Items[index].Name, quote: true));
            }

            file.AppendLine("],");
        }

        if (entry.Handler.Guards.Count > 0)
        {
            file.AppendLine("                Guards =");
            file.AppendLine("                [");

            foreach (var guard in entry.Handler.Guards.Items)
            {
                file.Append("                    ");
                file.Append(guard.Expression);
                file.AppendLine(",");
            }

            file.AppendLine("                ],");
        }

        file.AppendLine("            },");
    }

    private static string CreateRouteExpression(RouteDeclaration route)
    {
        if (route.Kind is not { } kind)
        {
            return "new global::Trivium.Routing.FallbackRoute()";
        }

        var kindName = "global::Trivium.Updates.UpdateKind." + kind;

        if (route.Template is not { } template)
        {
            return $"new global::Trivium.Routing.DefaultRoute({kindName})";
        }

        var literal = SymbolDisplay.FormatLiteral(template.Text, quote: true);
        var ignoreCase = template.IgnoreCase ? ", ignoreCase: true" : string.Empty;

        return kind switch
        {
            UpdateKind.CallbackQuery => $"new global::Trivium.Routing.CallbackQueryRoute({literal}{ignoreCase})",
            UpdateKind.InlineQuery => $"new global::Trivium.Routing.InlineQueryRoute({literal}{ignoreCase})",
            UpdateKind.WidgetQuery => $"new global::Trivium.Routing.WidgetQueryRoute({literal}{ignoreCase})",
            UpdateKind.SharedWidgetQuery =>
                $"new global::Trivium.Routing.SharedWidgetQueryRoute({literal}{ignoreCase})",
            _ => $"new global::Trivium.Routing.MessageRoute({kindName}, {literal}{ignoreCase})"
        };
    }
}
