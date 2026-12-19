namespace Trivium.Generators.Tests.Scenarios.CodeFixes;

public sealed class GeneratorCodeFixTests
{
    [Fact]
    public async Task CodeFix_WhenCallbackDataIsNotPartial_AddsPartial()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed record MenuCallback(int Id);
            """;

        // Act
        var fixedSource = await CodeFixTestHost.ApplyFixAsync(source, "TRIVIUM0006");

        // Assert
        Assert.Contains("internal sealed partial record MenuCallback", fixedSource);
    }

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
        var fixedSource = await CodeFixTestHost.ApplyFixAsync(source, "TRIVIUM0010");

        // Assert
        Assert.Contains("[CommandDescription(\"Start\")]", fixedSource);
    }
}
