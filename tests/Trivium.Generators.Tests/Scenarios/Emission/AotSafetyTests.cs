namespace Trivium.Generators.Tests.Scenarios.Emission;

/// <summary>
/// Guards the generated code against the reflection APIs the AOT design forbids. Generated files are compiled into the
/// consumer assembly, so they must stay reflection-free for the trim and Native AOT analyzers to see no runtime lookups.
/// </summary>
public sealed class AotSafetyTests
{
    private static readonly string[] _reflectionApis =
    [
        "System.Reflection",
        "MethodInfo",
        "DynamicInvoke",
        "Activator",
        "MakeGenericType"
    ];

    [Fact]
    public void GeneratedCode_UsesNoReflection()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Commands
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal sealed class Menu
            {
                [CallbackQuery("menu:{id}")]
                public Task Open(TriviumContext ctx, CallbackQuery query, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [WidgetQuery("date:select:{date}")]
                public Task Select(TriviumContext ctx, WidgetQuery query, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(6, run.GeneratedTrees.Length);

        var generated = string.Join("\n", run.GeneratedTrees.Select(static tree => tree.ToString()));

        Assert.All(
            _reflectionApis,
            api => Assert.DoesNotContain(api, generated, StringComparison.Ordinal));
    }
}
