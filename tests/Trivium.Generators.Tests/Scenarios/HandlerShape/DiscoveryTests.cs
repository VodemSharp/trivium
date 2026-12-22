namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class DiscoveryTests
{
    [Fact]
    public void Handler_WhenTheAttributeIsNotARoute_IsIgnored()
    {
        // Arrange
        const string source = """
            internal static class SampleController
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
            internal static class SampleController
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
    public void Handler_WhenDeclaredWithTheGenericAttributeForWidgetQueries_ReadsTheKinds()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [UpdateHandler(UpdateKind.WidgetQuery)]
                public static Task OnWidgetQuery(WidgetQuery query, TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [UpdateHandler(UpdateKind.SharedWidgetQuery)]
                public static Task OnSharedWidgetQuery(
                    SharedWidgetQuery query,
                    TriviumContext ctx,
                    CancellationToken ct)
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
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [EditedMessageCommand("/start")]
                [CommandDescription("Start")]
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
