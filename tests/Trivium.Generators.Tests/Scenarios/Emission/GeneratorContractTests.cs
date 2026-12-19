namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class GeneratorContractTests
{
    private const string Source = """
        [BotController]
        internal sealed class SampleController
        {
            [MessageCommand("/start")]
            [CommandDescription("Start")]
            public Task Start()
            {
                return Task.CompletedTask;
            }

            [CallbackQuery("menu:{id}")]
            public Task Menu(MenuCallback data)
            {
                return Task.CompletedTask;
            }

            [UpdateHandler]
            public Task CatchAll()
            {
                return Task.CompletedTask;
            }
        }

        [CallbackData]
        internal sealed partial record MenuCallback(int Id);
        """;

    private static readonly string[] _hintNames =
    [
        "TriviumApplication.g.cs",
        "TriviumRouteTable.g.cs",
        "TriviumServiceMap.g.cs",
        "TriviumHandlerInvoker.g.cs",
        "TriviumCommandManifest.g.cs",
        "TriviumAllowedUpdateSet.g.cs",
        "TriviumCallbackDataSerializer.g.cs"
    ];

    [Fact]
    public void Generators_EmitEveryArtifactWithAGeneratedCodeAttribute()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var sources = _hintNames
            .Select(hintName => GeneratorTestHost.GetGeneratedSource(run, hintName))
            .ToArray();

        // Assert
        Assert.Empty(run.CompilationErrors);

        foreach (var source in sources)
        {
            Assert.Contains("[global::System.CodeDom.Compiler.GeneratedCode(\"Trivium.Generators\"", source);
        }
    }

    [Fact]
    public void Generators_AreDeterministicAcrossRuns()
    {
        // Act
        var first = GeneratorTestHost.Run(Source);
        var second = GeneratorTestHost.Run(Source);

        var firstSources = first.GeneratedTrees
            .Select(static tree => (tree.FilePath, Source: tree.ToString()))
            .ToArray();

        var secondSources = second.GeneratedTrees
            .Select(static tree => (tree.FilePath, Source: tree.ToString()))
            .ToArray();

        // Assert
        Assert.Equal(firstSources, secondSources);
    }

    [Fact]
    public void Generators_UseSingularArtifactTypeNames()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        var expected = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["TriviumApplication.g.cs"] = "class TriviumApplication",
            ["TriviumRouteTable.g.cs"] = "class TriviumRouteTableProvider",
            ["TriviumServiceMap.g.cs"] = "class TriviumServiceMap",
            ["TriviumHandlerInvoker.g.cs"] = "class TriviumHandlerInvoker",
            ["TriviumCommandManifest.g.cs"] = "class TriviumCommandManifest",
            ["TriviumAllowedUpdateSet.g.cs"] = "class TriviumAllowedUpdateSet",
            ["TriviumCallbackDataSerializer.g.cs"] = "class TriviumCallbackDataSerializer"
        };

        // Act
        var sources = expected.Keys.ToDictionary(
            static hintName => hintName,
            hintName => GeneratorTestHost.GetGeneratedSource(run, hintName));

        // Assert
        Assert.Empty(run.CompilationErrors);

        foreach (var pair in expected)
        {
            Assert.Contains(pair.Value, sources[pair.Key]);
        }
    }
}
