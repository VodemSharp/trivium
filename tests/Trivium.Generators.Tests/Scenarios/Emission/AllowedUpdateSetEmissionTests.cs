using System.Reflection;
using Telegram.Bot.Types.Enums;

namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class AllowedUpdateSetEmissionTests
{
    private const string Source = """
        [BotController]
        internal static class SampleController
        {
            [MessageCommand("/start")]
            [CommandDescription("Start")]
            public static Task Start()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/again")]
            [CommandDescription("Again")]
            public static Task Again()
            {
                return Task.CompletedTask;
            }

            [CallbackQuery("menu:{id}")]
            public static Task Menu()
            {
                return Task.CompletedTask;
            }

            [Poll]
            public static Task OnPoll()
            {
                return Task.CompletedTask;
            }
        }
        """;

    [Fact]
    public void GeneratedSource_EmitsTheRoutedKinds()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumAllowedUpdateSet.g.cs");

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("namespace Trivium.Generated;", generated);
        Assert.Contains("internal static class TriviumAllowedUpdateSet", generated);
        Assert.Contains("global::Telegram.Bot.Types.Enums.UpdateType.Message,", generated);
        Assert.Contains("global::Telegram.Bot.Types.Enums.UpdateType.CallbackQuery,", generated);
        Assert.Contains("global::Telegram.Bot.Types.Enums.UpdateType.Poll,", generated);
        Assert.DoesNotContain("global::Telegram.Bot.Types.Enums.UpdateType.EditedMessage,", generated);
    }

    [Fact]
    public void GeneratedSet_ListsEachRoutedKindOnce()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var types = CreateSet(run, "main");

        // Assert
        Assert.Equal([UpdateType.Message, UpdateType.CallbackQuery, UpdateType.Poll], types);
    }

    [Fact]
    public void GeneratedSet_WithAFallback_ListsEveryKind()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [UpdateHandler]
                public static Task Fallback()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var types = CreateSet(GeneratorTestHost.Run(source), "main");

        // Assert
        var expected = Enum.GetValues<UpdateType>()
            .Where(static type => type != UpdateType.Unknown)
            .ToArray();

        Assert.Equal(expected.Length, types.Count);
        Assert.All(expected, type => Assert.Contains(type, types));
    }

    [Fact]
    public void GeneratedSet_SelectsKindsForTheBot()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [Bot("main")]
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [CallbackQuery("menu:{id}")]
                public static Task Menu()
                {
                    return Task.CompletedTask;
                }

                [Poll]
                public static Task OnPoll()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var main = CreateSet(run, "main");
        var admin = CreateSet(run, "admin");
        var other = CreateSet(run, "other");

        // Assert
        Assert.Equal([UpdateType.Message, UpdateType.Poll], main);
        Assert.Equal([UpdateType.CallbackQuery, UpdateType.Poll], admin);
        Assert.Equal([UpdateType.Poll], other);
    }

    [Fact]
    public void GeneratedSet_WhenTheFallbackIsScoped_AppliesItToThatBotOnly()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [Bot("main")]
                [UpdateHandler]
                public static Task Fallback()
                {
                    return Task.CompletedTask;
                }

                [Poll]
                public static Task OnPoll()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var main = CreateSet(run, "main");
        var admin = CreateSet(run, "admin");

        // Assert
        var allTypes = Enum.GetValues<UpdateType>();

        Assert.Equal(allTypes.Length - 1, main.Count);
        Assert.Contains(UpdateType.CallbackQuery, main);
        Assert.Equal([UpdateType.Poll], admin);
    }

    [Fact]
    public void GeneratedSource_IsDeterministic()
    {
        // Act
        var first = GeneratorTestHost.GetGeneratedSource(
            GeneratorTestHost.Run(Source),
            "TriviumAllowedUpdateSet.g.cs");

        var second = GeneratorTestHost.GetGeneratedSource(
            GeneratorTestHost.Run(Source),
            "TriviumAllowedUpdateSet.g.cs");

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void GeneratedSet_WithoutHandlers_IsEmpty()
    {
        // Arrange
        const string source = """
            internal static class Nothing
            {
                public static Task Run()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var types = CreateSet(GeneratorTestHost.Run(source), "main");

        // Assert
        Assert.Empty(types);
    }

    private static IReadOnlyList<UpdateType> CreateSet(GeneratorRun run, string botName)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        var assembly = Assembly.Load(stream.ToArray());
        var set = assembly.GetType("Trivium.Generated.TriviumAllowedUpdateSet", throwOnError: true);
        Assert.NotNull(set);

        var method = set.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<string, IReadOnlyList<UpdateType>>>();

        return create(botName);
    }
}
