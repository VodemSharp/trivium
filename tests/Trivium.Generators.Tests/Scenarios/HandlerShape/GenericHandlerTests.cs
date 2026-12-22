namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class GenericHandlerTests
{
    [Fact]
    public void Handler_WhenGeneric_Reports0013()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start<T>(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0013"], GeneratorTestHost.GetDiagnosticIds(run));
    }
}
