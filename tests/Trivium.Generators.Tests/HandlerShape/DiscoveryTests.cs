namespace Trivium.Generators.Tests.HandlerShape;

public sealed class DiscoveryTests
{
    [Fact]
    public void Handler_WhenTheAttributeIsNotARoute_IsIgnored()
    {
        // Arrange
        const string source = """
            internal static class Handlers
            {
                [System.Obsolete]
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

    [Fact]
    public void Handler_WhenDeclaredWithTheGenericAttribute_ReadsTheKind()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [UpdateHandler(UpdateKind.Poll)]
                public static Task OnPoll(Poll poll, TriviumContext ctx, CancellationToken ct)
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

    [Fact]
    public void Handler_WithTwoRoutesSharingAPayload_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                [EditedMessageCommand("/start", Description = "Start")]
                public static Task Start(Message message, TriviumContext ctx, CancellationToken ct)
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
