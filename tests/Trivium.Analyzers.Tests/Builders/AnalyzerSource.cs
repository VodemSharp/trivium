namespace Trivium.Analyzers.Tests.Builders;

/// <summary>
/// Composes analyzer test sources: optional declarations, a method with the given signature and body, and optional
/// extra members.
/// </summary>
internal static class AnalyzerSource
{
    internal static string Create(string body, string declarations)
    {
        return Create("internal static object Run()", body, declarations, members: string.Empty);
    }

    internal static string Create(string signature, string body, string declarations, string members)
    {
        return $$"""
            {{declarations}}

            internal static class Sample
            {
                {{signature}}
                {
            {{Indent(body, "        ")}}
                }
            {{Indent(members, "    ")}}
            }
            """;
    }

    private static string Indent(string text, string indentation)
    {
        if (text.Length == 0)
        {
            return string.Empty;
        }

        var lines = text.Split('\n').Select(line => indentation + line);

        return string.Join("\n", lines);
    }
}
