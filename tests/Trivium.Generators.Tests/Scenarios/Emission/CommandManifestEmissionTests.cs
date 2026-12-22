using System.Reflection;
using Microsoft.CodeAnalysis;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class CommandManifestEmissionTests
{
    private const string Source = """
        [BotController]
        internal static class Commands
        {
            [MessageCommand("/start")]
            [CommandDescription("Start the bot")]
            [CommandOrder(2)]
            public static Task Start()
            {
                return Task.CompletedTask;
            }

            [EditedMessageCommand("/start")]
            [CommandDescription("Start again")]
            [CommandOrder(5)]
            public static Task StartEdited()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/help {topic}")]
            [CommandDescription("Help on a topic")]
            [CommandOrder(1)]
            public static Task Help()
            {
                return Task.CompletedTask;
            }

            [BusinessMessage("/biz")]
            [CommandDescription("Business command")]
            [CommandOrder(3)]
            public static Task Business()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/hidden")]
            [CommandDescription("Secret")]
            [CommandHidden]
            public static Task Hidden()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/nodesc")]
            public static Task NoDescription()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("/UPPER")]
            [CommandDescription("Upper")]
            public static Task Upper()
            {
                return Task.CompletedTask;
            }

            [MessageCommand("echo {text}")]
            [CommandDescription("Echo")]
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
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumCommandManifest.g.cs");

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("namespace Trivium.Generated;", generated);
        Assert.Contains("internal static class TriviumCommandManifest", generated);
        Assert.Contains("new global::Trivium.Routing.CommandManifestEntry(", generated);
        Assert.Contains("command: \"help\",", generated);
        Assert.Contains("description: \"Help on a topic\",", generated);
        Assert.Contains("command: \"start\",", generated);
        Assert.Contains("description: \"Start the bot\",", generated);
        Assert.Contains("command: \"biz\",", generated);
        Assert.Contains("description: \"Business command\",", generated);
        Assert.Contains("command: \"hidden\",", generated);
        Assert.Contains("hidden: true,", generated);
        Assert.DoesNotContain("nodesc", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("UPPER", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("post", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("menu", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("echo", generated, StringComparison.Ordinal);
    }

    [Fact]
    public void GeneratedManifest_ListsEachCommandOnceInOrder()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var commands = CreateCommands(run, "main");

        // Assert
        Assert.Equal(["help", "start", "biz"], commands.Select(static command => command.Command));
        Assert.Equal(
            ["Help on a topic", "Start the bot", "Business command"],
            commands.Select(static command => command.Description));
    }

    [Fact]
    public void GeneratedManifest_SelectsCommandsForTheBot()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Commands
            {
                [Bot("main")]
                [MessageCommand("/maincmd")]
                [CommandDescription("Main command")]
                [CommandOrder(1)]
                public static Task MainCommand()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/admincmd")]
                [CommandDescription("Admin command")]
                [CommandOrder(2)]
                public static Task AdminCommand()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/allcmd")]
                [CommandDescription("All bots")]
                [CommandOrder(3)]
                public static Task AllCommand()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var main = CreateCommands(run, "main");
        var admin = CreateCommands(run, "admin");
        var other = CreateCommands(run, "other");

        // Assert
        Assert.Equal(["maincmd", "allcmd"], main.Select(static command => command.Command));
        Assert.Equal(["admincmd", "allcmd"], admin.Select(static command => command.Command));
        Assert.Equal(["allcmd"], other.Select(static command => command.Command));
    }

    [Fact]
    public void GeneratedManifest_WhenTheMethodOverridesTheClassScope_UsesTheMethodScope()
    {
        // Arrange
        const string source = """
            [BotController]
            [Bot("main")]
            internal static class Commands
            {
                [MessageCommand("/classcmd")]
                [CommandDescription("Class command")]
                public static Task ClassCommand()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/overridecmd")]
                [CommandDescription("Override command")]
                public static Task OverrideCommand()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var main = CreateCommands(run, "main");
        var admin = CreateCommands(run, "admin");
        var other = CreateCommands(run, "other");

        // Assert
        Assert.Equal(["classcmd"], main.Select(static command => command.Command));
        Assert.Equal(["overridecmd"], admin.Select(static command => command.Command));
        Assert.Empty(other);
    }

    [Fact]
    public void GeneratedSource_IsDeterministic()
    {
        // Act
        var first = GeneratorTestHost.GetGeneratedSource(GeneratorTestHost.Run(Source), "TriviumCommandManifest.g.cs");
        var second = GeneratorTestHost.GetGeneratedSource(GeneratorTestHost.Run(Source), "TriviumCommandManifest.g.cs");

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void GeneratedManifest_WithoutHandlers_IsEmpty()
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
        var commands = CreateCommands(GeneratorTestHost.Run(source), "main");

        // Assert
        Assert.Empty(commands);
    }

    [Fact]
    public void GeneratedManifest_EmitsScopeLanguageHiddenAndEphemeralMetadata()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Commands
            {
                [MessageCommand("/start")]
                [CommandDescription("Start the bot")]
                [CommandDescription("Starte den Bot", Language = "DE")]
                [CommandScope(BotCommandScopeType.AllGroupChats)]
                [CommandEphemeral]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/hidden")]
                [CommandDescription("Secret")]
                [CommandHidden]
                public static Task Hidden()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var entries = CreateEntries(run, "main");
        var commands = CreateCommands(run, "main");

        // Assert
        Assert.Empty(run.CompilationErrors);

        var start = Assert.Single(entries, static entry => entry is { Command: "start", Language: null });

        Assert.Equal("Start the bot", start.Description);
        Assert.Equal(BotCommandScopeType.AllGroupChats, start.Scope);
        Assert.Null(start.Language);
        Assert.False(start.Hidden);
        Assert.True(start.Ephemeral);

        var translation = Assert.Single(entries, static entry => entry is { Command: "start", Language: "de" });

        Assert.Equal("Starte den Bot", translation.Description);
        Assert.Equal(BotCommandScopeType.AllGroupChats, translation.Scope);
        Assert.True(translation.Ephemeral);

        var hidden = Assert.Single(entries, static entry => entry.Command == "hidden");

        Assert.True(hidden.Hidden);
        Assert.Equal(["start"], commands.Select(static command => command.Command));
        Assert.True(commands[0].IsEphemeral);
    }

    [Fact]
    public void GeneratedManifest_NormalizesTemplateWhitespaceLikeRouting()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Commands
            {
                [MessageCommand("/start   ")]
                [CommandDescription("Start the bot")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        var run = GeneratorTestHost.Run(source);

        // Act
        var entries = CreateEntries(run, "main");
        var table = CreateRouteTable(run);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var entry = Assert.Single(entries);
        var route = Assert.Single(table.Routes);

        Assert.Equal("start", entry.Command);
        Assert.Equal("/start   ", route is MessageRoute messageRoute ? messageRoute.Text : null);

        var match = new RouteMatcher(table, botUsername: "bot").Match(UpdateKind.Message, "/start@bot   arg");

        Assert.NotNull(match);
        Assert.Equal("arg", match.Arguments.Raw);
    }

    [Fact]
    public void GeneratedManifest_WhenCommandMetadataIsInvalid_Reports0017()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Commands
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                [CommandDescription("Again")]
                [CommandDescription("Starte den Bot", Language = "de")]
                [CommandDescription("Starte nochmal", Language = "DE")]
                [CommandDescription("Bonjour", Language = "english")]
                [CommandScope((BotCommandScopeType)99)]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostics = run.Diagnostics.Where(static diagnostic => diagnostic.Id == "TRIVIUM0017").ToArray();

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(4, diagnostics.Length);
        Assert.All(diagnostics, static diagnostic => Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity));
    }

    private static TriviumRouteTable CreateRouteTable(GeneratorRun run)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        var assembly = Assembly.Load(stream.ToArray());
        var provider = assembly.GetType("Trivium.Generated.TriviumRouteTableProvider", throwOnError: true);
        Assert.NotNull(provider);

        var method = provider.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<TriviumRouteTable>>();

        return create();
    }

    private static IReadOnlyList<BotCommand> CreateCommands(GeneratorRun run, string botName)
    {
        var manifest = GetManifestType(run);
        var method = manifest.GetMethod("CreateCommands", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<string, IReadOnlyList<BotCommand>>>();

        return create(botName);
    }

    private static IReadOnlyList<CommandManifestEntry> CreateEntries(GeneratorRun run, string botName)
    {
        var manifest = GetManifestType(run);
        var method = manifest.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<string, IReadOnlyList<CommandManifestEntry>>>();

        return create(botName);
    }

    private static Type GetManifestType(GeneratorRun run)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        var assembly = Assembly.Load(stream.ToArray());
        var manifest = assembly.GetType("Trivium.Generated.TriviumCommandManifest", throwOnError: true);
        Assert.NotNull(manifest);

        return manifest;
    }
}
