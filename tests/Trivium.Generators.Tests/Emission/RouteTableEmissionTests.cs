using System.Reflection;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Generators.Tests.Emission;

public sealed class RouteTableEmissionTests
{
    [Fact]
    public void GeneratedSource_EmitsTheRouteTableProvider()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start the bot", Order = 2)]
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

        var generated = GetGeneratedSource(run);

        Assert.Contains("namespace Trivium.Generated;", generated);
        Assert.Contains("internal sealed class TriviumRouteTableProvider", generated);
        Assert.Contains(
            "new global::Trivium.Routing.MessageRoute(global::Trivium.Updates.UpdateKind.Message, \"/start\")",
            generated);

        Assert.Contains("Description = \"Start the bot\",", generated);
        Assert.Contains("Order = 2,", generated);
    }

    [Fact]
    public void GeneratedSource_IsDeterministic()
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

                [Poll]
                public static Task OnPoll()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var first = GetGeneratedSource(GeneratorTestHost.Run(source));
        var second = GetGeneratedSource(GeneratorTestHost.Run(source));

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void GeneratedTable_ContainsTheDeclaredRoutes()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start the bot", Order = 2)]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }

                [Poll]
                public static Task OnPoll()
                {
                    return Task.CompletedTask;
                }

                [UpdateHandler]
                public static Task Fallback()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var table = CreateTable(run);

        // Assert
        Assert.Equal(3, table.Routes.Count);

        var fallback = Assert.IsType<FallbackRoute>(table.Routes[0]);
        Assert.Equal("Handlers.Fallback", fallback.Name);

        var defaultRoute = Assert.IsType<DefaultRoute>(table.Routes[1]);
        Assert.Equal(UpdateKind.Poll, defaultRoute.Kind);

        var message = Assert.IsType<MessageRoute>(table.Routes[2]);
        Assert.Equal(UpdateKind.Message, message.Kind);
        Assert.Equal("/start", message.Text);
        Assert.Equal("Start the bot", message.Description);
        Assert.Equal(2, message.Order);
    }

    [Fact]
    public void GeneratedTable_ContainsTheTextShapes()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [CallbackQuery("menu:{id}", IgnoreCase = true)]
                public static Task Menu()
                {
                    return Task.CompletedTask;
                }

                [InlineQuery("gif {query}", IgnoreCase = true)]
                public static Task Search()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var table = CreateTable(GeneratorTestHost.Run(source));

        // Assert
        var callback = Assert.IsType<CallbackQueryRoute>(table.Routes[0]);
        Assert.Equal("menu:{id}", callback.Text);
        Assert.True(callback.IgnoreCase);

        var inline = Assert.IsType<InlineQueryRoute>(table.Routes[1]);
        Assert.Equal("gif {query}", inline.Text);
        Assert.True(inline.IgnoreCase);
    }

    [Fact]
    public void GeneratedTable_ScopesRoutesToTheirBots()
    {
        // Arrange
        const string source = """
            [BotController]
            [Bot("main")]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }

                [Bot("admin")]
                [MessageCommand("/help", Description = "Help")]
                public static Task Help()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var table = CreateTable(GeneratorTestHost.Run(source));

        // Assert
        var help = Assert.IsType<MessageRoute>(table.Routes[0]);
        var start = Assert.IsType<MessageRoute>(table.Routes[1]);

        Assert.Equal(["admin"], help.Bots);
        Assert.Equal(["main"], start.Bots);
    }

    [Fact]
    public void GeneratedTable_IncludesGuardAttributes()
    {
        // Arrange
        const string source = """
            using System;
            using Trivium.Dispatch;

            [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
            internal sealed class RequireStateAttribute(string stateKey) : Attribute, IUpdateGuard
            {
                public string StateKey { get; } = stateKey;

                public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
                {
                    return ValueTask.FromResult(GuardResult.Allow);
                }
            }

            [BotController]
            [RequireState("controller")]
            internal static class Handlers
            {
                [MessageCommand("/start")]
                [RequireState("method")]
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

        var generated = GetGeneratedSource(run);

        Assert.Contains("Guards =", generated);
        Assert.Contains("new global::RequireStateAttribute(\"controller\"),", generated);
        Assert.Contains("new global::RequireStateAttribute(\"method\"),", generated);

        var table = CreateTable(run);
        var route = Assert.Single(table.Routes);

        Assert.Equal(2, route.Guards.Count);

        foreach (var routeGuard in route.Guards)
        {
            var type = routeGuard.GetType();
            Assert.Equal("RequireStateAttribute", type.Name);
        }
    }

    [Fact]
    public void GeneratedTable_WithoutHandlers_IsEmpty()
    {
        // Arrange
        const string source = """
            internal static class Handlers
            {
                public static Task Nothing()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var table = CreateTable(GeneratorTestHost.Run(source));

        // Assert
        Assert.Empty(table.Routes);
    }

    private static string GetGeneratedSource(GeneratorRun run)
    {
        return GeneratorTestHost.GetGeneratedSource(run, "TriviumRouteTable.g.cs");
    }

    private static TriviumRouteTable CreateTable(GeneratorRun run)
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
}
