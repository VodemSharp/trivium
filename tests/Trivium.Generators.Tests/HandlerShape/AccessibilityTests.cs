namespace Trivium.Generators.Tests.HandlerShape;

public sealed class AccessibilityTests
{
    [Fact]
    public void Handler_WhenTheMethodIsPrivate_Reports0013()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                private static Task Start(TriviumContext ctx, CancellationToken ct)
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

    [Fact]
    public void Handler_WhenANestedTypeIsPrivate_Reports0013()
    {
        // Arrange
        const string source = """
            internal static class Handlers
            {
                [BotController]
                private static class Admin
                {
                    [MessageCommand("/ban", Description = "Ban")]
                    public static Task Ban(TriviumContext ctx, CancellationToken ct)
                    {
                        return Task.CompletedTask;
                    }
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0013"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WhenItIsALocalFunction_Reports0013()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                public static void Setup()
                {
                    [MessageCommand("/start", Description = "Start")]
                    static Task Start(TriviumContext ctx, CancellationToken ct)
                    {
                        return Task.CompletedTask;
                    }
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0013"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WhenInternal_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                internal static Task Start(TriviumContext ctx, CancellationToken ct)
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
