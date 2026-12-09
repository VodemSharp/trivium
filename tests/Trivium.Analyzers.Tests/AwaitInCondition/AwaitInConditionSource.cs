namespace Trivium.Analyzers.Tests.AwaitInCondition;

/// <summary>The async scenario every AwaitInCondition test compiles against.</summary>
internal static class AwaitInConditionSource
{
    internal static string Create(string body)
    {
        return AnalyzerSource.Create(
            "public static async Task Run()",
            body,
            """
            using System;
            using System.Threading.Tasks;
            """,
            "private static Task<bool> CheckAsync() => Task.FromResult(true);");
    }
}
