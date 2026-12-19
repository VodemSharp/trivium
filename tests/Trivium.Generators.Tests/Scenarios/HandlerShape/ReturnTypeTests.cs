namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class ReturnTypeTests
{
    [Theory]
    [InlineData("Task")]
    [InlineData("Task<int>")]
    [InlineData("ValueTask")]
    [InlineData("ValueTask<int>")]
    public void Handler_WithSupportedReturnType_IsClean(string returnType)
    {
        // Arrange
        var source = $$"""
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static {{returnType}} Start(TriviumContext ctx, CancellationToken ct)
                {
                    return default;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void Handler_WhenReturningVoid_Reports0004()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static void Start(TriviumContext ctx, CancellationToken ct)
                {
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0004"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WhenReturningAnUnsupportedType_Reports0004()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static int Start(TriviumContext ctx, CancellationToken ct)
                {
                    return 0;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0004"], GeneratorTestHost.GetDiagnosticIds(run));
    }
}
