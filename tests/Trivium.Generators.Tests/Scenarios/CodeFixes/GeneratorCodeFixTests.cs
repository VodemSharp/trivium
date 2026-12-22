namespace Trivium.Generators.Tests.Scenarios.CodeFixes;

public sealed class GeneratorCodeFixTests
{
    [Fact]
    public async Task CodeFix_WhenACommandHasNoDescription_AddsTheHandlerName()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var fixedSource = await CodeFixTestHost.ApplyFixAsync(source, "TRIVIUM0009");

        // Assert
        Assert.Contains("[CommandDescription(\"Start\")]", fixedSource);
    }
}
