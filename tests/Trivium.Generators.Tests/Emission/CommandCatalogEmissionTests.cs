using System.Reflection;
using Telegram.Bot.Types;

namespace Trivium.Generators.Tests.Emission;

public sealed class CommandCatalogEmissionTests
{
    private const string Source = """
        [BotController]
        internal static class Commands
        {
            [MessageCommand("/start", Description = "Start the bot", Order = 2)]
            public static Task Start()
            {
                return Task.CompletedTask;
            }

            [EditedMessageCommand("/start", Description = "Start again", Order = 5)]
            public static Task StartEdited()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/help {topic}", Description = "Help on a topic", Order = 1)]
            public static Task Help()
            {
                return Task.CompletedTask;
            }

            [BusinessMessage("/biz", Description = "Business command", Order = 3)]
            public static Task Business()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/hidden", Description = "Secret", Hidden = true)]
            public static Task Hidden()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/nodesc")]
            public static Task NoDescription()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/UPPER", Description = "Upper")]
            public static Task Upper()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("echo {text}", Description = "Echo")]
            public static Task Echo()
            {
                return Task.CompletedTask;
            }

            [ChannelPostCommand("/post")]
            public static Task Post()
            {
                return Task.CompletedTask;
            }

            [CallbackQuery("menu:{id}")]
            public static Task Menu()
            {
                return Task.CompletedTask;
            }
        }
        """;

    [Fact]
    public void GeneratedSource_EmitsTheAdvertisedCommands()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumCommandCatalog.g.cs");

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("namespace Trivium.Generated;", generated);
        Assert.Contains("internal static class TriviumCommandCatalog", generated);
        Assert.Contains("new global::Telegram.Bot.Types.BotCommand(\"help\", \"Help on a topic\"),", generated);
        Assert.Contains("new global::Telegram.Bot.Types.BotCommand(\"start\", \"Start the bot\"),", generated);
        Assert.Contains("new global::Telegram.Bot.Types.BotCommand(\"biz\", \"Business command\"),", generated);
        Assert.DoesNotContain("hidden", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("nodesc", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("UPPER", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("post", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("menu", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("echo", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratedCatalog_ListsEachCommandOnceInOrder()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var commands = CreateCatalog(run, "main");

        // Assert
        Assert.Equal(["help", "start", "biz"], commands.Select(static command => command.Command));
        Assert.Equal(
            ["Help on a topic", "Start the bot", "Business command"],
            commands.Select(static command => command.Description));
    }

    [Fact]
    public void GeneratedCatalog_SelectsCommandsForTheBot()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Commands
            {
                [Bot("main")]
                [MessageCommand("/maincmd", Description = "Main command", Order = 1)]
                public static Task MainCommand()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/admincmd", Description = "Admin command", Order = 2)]
                public static Task AdminCommand()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/allcmd", Description = "All bots", Order = 3)]
                public static Task AllCommand()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var main = CreateCatalog(run, "main");
        var admin = CreateCatalog(run, "admin");
        var other = CreateCatalog(run, "other");

        // Assert
        Assert.Equal(["maincmd", "allcmd"], main.Select(static command => command.Command));
        Assert.Equal(["admincmd", "allcmd"], admin.Select(static command => command.Command));
        Assert.Equal(["allcmd"], other.Select(static command => command.Command));
    }

    [Fact]
    public void GeneratedCatalog_WhenTheMethodOverridesTheClassScope_UsesTheMethodScope()
    {
        // Arrange
        const string source = """
            [BotController]
            [Bot("main")]
            internal static class Commands
            {
                [MessageCommand("/classcmd", Description = "Class command")]
                public static Task ClassCommand()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/overridecmd", Description = "Override command")]
                public static Task OverrideCommand()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var main = CreateCatalog(run, "main");
        var admin = CreateCatalog(run, "admin");
        var other = CreateCatalog(run, "other");

        // Assert
        Assert.Equal(["classcmd"], main.Select(static command => command.Command));
        Assert.Equal(["overridecmd"], admin.Select(static command => command.Command));
        Assert.Empty(other);
    }

    [Fact]
    public void GeneratedSource_IsDeterministic()
    {
        // Act
        var first = GeneratorTestHost.GetGeneratedSource(GeneratorTestHost.Run(Source), "TriviumCommandCatalog.g.cs");
        var second = GeneratorTestHost.GetGeneratedSource(GeneratorTestHost.Run(Source), "TriviumCommandCatalog.g.cs");

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void GeneratedCatalog_WithoutHandlers_IsEmpty()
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
        var commands = CreateCatalog(GeneratorTestHost.Run(source), "main");

        // Assert
        Assert.Empty(commands);
    }

    private static IReadOnlyList<BotCommand> CreateCatalog(GeneratorRun run, string botName)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        var assembly = Assembly.Load(stream.ToArray());
        var catalog = assembly.GetType("Trivium.Generated.TriviumCommandCatalog", throwOnError: true);
        Assert.NotNull(catalog);

        var method = catalog.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<string, IReadOnlyList<BotCommand>>>();

        return create(botName);
    }
}
