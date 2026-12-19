namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class ParameterTests
{
    [Fact]
    public void Handler_WithAnUnsupportedParameterType_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, string value, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithTwoContextParameters_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext first, TriviumContext second, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithTwoArgumentsParameters_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(CommandArguments first, CommandArguments second)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithAPayloadOfAnotherKind_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [Poll]
                public static Task OnPoll(Message message)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WhenCatchAllTakesAPayload_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [UpdateHandler]
                public static Task Fallback(Message message)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithCallbackDataOnAMessageRoute_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(MenuCallback data)
                {
                    return Task.CompletedTask;
                }
            }

            [CallbackData]
            public sealed partial record MenuCallback(string Id);
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithTwoPayloads_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(Message first, Message second)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithARefParameter_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(ref CommandArguments args)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithAParamsParameter_Reports0005()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(params string[] values)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0005"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Handler_WithEveryAllowedSlot_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [CallbackQuery("menu:{id}")]
                public static Task Open(TriviumContext ctx, MenuCallback data, CommandArguments args, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [CallbackData]
            public sealed partial record MenuCallback(string Id);
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }
}
