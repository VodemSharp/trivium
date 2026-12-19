namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class UnknownKindTests
{
    [Fact]
    public void Handler_WhenTargetingUnknownKind_Reports0008()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [UpdateHandler(UpdateKind.Unknown)]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0008"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WhenCatchAll_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [UpdateHandler]
                public static Task Fallback(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }
}
