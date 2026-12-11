namespace Trivium.Generators.Tests.Diagnostics;

public sealed class RouteConflictTests
{
    [Fact]
    public void Routes_WithTheSameTemplate_Report0001()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "One")]
                public static Task One()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/start", Description = "Two")]
                public static Task Two()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0001"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Routes_WithDifferentCaptureNames_Report0001()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/user {id}", Description = "One")]
                public static Task One()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/user {name}", Description = "Two")]
                public static Task Two()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0001"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Routes_ThatCanMatchTheSameText_Report0002()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/a {x} c", Description = "One")]
                public static Task One()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/a b {y}", Description = "Two")]
                public static Task Two()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0002"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Routes_WithDifferentCaseHandling_Report0002()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "One")]
                public static Task One()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/start", Description = "Two", IgnoreCase = true)]
                public static Task Two()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0002"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Routes_ThatCannotOverlap_AreClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/help", Description = "Help")]
                public static Task Help()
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
    public void Routes_WithTheSameTextOnDifferentKinds_AreClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }

                [EditedMessageCommand("/start", Description = "Edited start")]
                public static Task EditedStart()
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
    public void TwoDefaultsForTheSameKind_Report0003()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Poll]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [Poll]
                public static Task Second()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0003"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void TwoCatchAllRoutes_Report0003()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [UpdateHandler]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [UpdateHandler]
                public static Task Second()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0003"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Route_WithoutADescription_Reports0010()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0010"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void CallbackRoute_WithoutADescription_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [CallbackQuery("menu:{id}")]
                public static Task Menu()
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
    public void InlineQueryRoute_WithoutADescription_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [InlineQuery("gif {query}")]
                public static Task Search()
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
    public void HiddenRoute_WithoutADescription_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Hidden = true)]
                public static Task Start()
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
    public void CallbackTemplate_WithAnEmptySegment_Reports0015()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [CallbackQuery("menu::settings")]
                public static Task Menu()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0015"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void MessageTemplate_WithAPartialCapture_Reports0015()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/user {id}-x", Description = "Lookup")]
                public static Task Lookup()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0015"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Routes_ForDifferentBots_AreNotDuplicates()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Bot("main")]
                [MessageCommand("/start", Description = "Main")]
                public static Task MainStart()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/start", Description = "Admin")]
                public static Task AdminStart()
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
    public void Routes_WhenOneIsUnscoped_AreDuplicates()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "All")]
                public static Task AllStart()
                {
                    return Task.CompletedTask;
                }

                [Bot("main")]
                [MessageCommand("/start", Description = "Main")]
                public static Task MainStart()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0001"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Routes_WhenScopesOverlap_AreDuplicates()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Bot("main")]
                [Bot("admin")]
                [MessageCommand("/start", Description = "Shared")]
                public static Task SharedStart()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/start", Description = "Admin")]
                public static Task AdminStart()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0001"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    [Fact]
    public void Defaults_ForDifferentBots_AreAllowed()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Bot("main")]
                [MessageCommand]
                public static Task MainDefault()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand]
                public static Task AdminDefault()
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
    public void Fallbacks_ForDifferentBots_AreAllowed()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Bot("main")]
                [UpdateHandler]
                public static Task MainFallback()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [UpdateHandler]
                public static Task AdminFallback()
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
    public void Fallbacks_WhenOneIsUnscoped_Conflict()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [UpdateHandler]
                public static Task AllFallback()
                {
                    return Task.CompletedTask;
                }

                [Bot("main")]
                [UpdateHandler]
                public static Task MainFallback()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0003"], GeneratorTestHost.GetDiagnosticIds(run));
    }
}
