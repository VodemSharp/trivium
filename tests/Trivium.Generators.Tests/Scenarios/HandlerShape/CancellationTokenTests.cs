namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class CancellationTokenTests
{
    [Fact]
    public void Handler_WithTwoCancellationTokens_Reports0011()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(CancellationToken first, CancellationToken second)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0011"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithOneCancellationToken_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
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
        Assert.Empty(run.Diagnostics);
    }
}
