using System.Reflection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Routing;

namespace Trivium.Generators.Tests.Emission;

public sealed class ApplicationEmissionTests
{
    private const string Source = """
        [BotController]
        internal static class Handlers
        {
            [MessageCommand("/start", Description = "Start")]
            public static Task Start()
            {
                return Task.CompletedTask;
            }
        }
        """;

    [Fact]
    public void GeneratedSource_EmitsTheApplicationComposition()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumApplication.g.cs");

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("namespace Trivium.Generated;", generated);
        Assert.Contains(
            "internal sealed class TriviumApplication : global::Trivium.Hosting.ITriviumApplication",
            generated);

        Assert.Contains("TriviumRouteTableProvider.Create()", generated);
        Assert.Contains("new global::Trivium.Generated.TriviumHandlerInvoker()", generated);
        Assert.Contains("TriviumServiceMap.Register(services)", generated);
        Assert.Contains("TriviumCommandCatalog.Create(botName)", generated);
        Assert.Contains("TriviumAllowedUpdateSet.Create(botName)", generated);
    }

    [Fact]
    public void GeneratedApplication_DelegatesToTheGeneratedArtifacts()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var application = assembly.GetType("Trivium.Generated.TriviumApplication", throwOnError: true);
        Assert.NotNull(application);

        var createTable = CreateDelegate<Func<TriviumRouteTable>>(application, "CreateRouteTable");
        var createInvoker = CreateDelegate<Func<IHandlerInvoker>>(application, "CreateHandlerInvoker");
        var getCommands = CreateDelegate<Func<string, IReadOnlyList<BotCommand>>>(application, "GetCommands");
        var getAllowedUpdates = CreateDelegate<Func<string, IReadOnlyList<UpdateType>>>(
            application,
            "GetAllowedUpdates");

        // Act
        var table = createTable();
        var invoker = createInvoker();
        var commands = getCommands("main");
        var allowedUpdates = getAllowedUpdates("main");

        // Assert
        var route = Assert.Single(table.Routes);

        Assert.True(invoker.CanInvoke(route.Id));
        Assert.Equal(["start"], commands.Select(static command => command.Command));
        Assert.Equal([UpdateType.Message], allowedUpdates);
    }

    private static Assembly BuildAssembly(GeneratorRun run)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return Assembly.Load(stream.ToArray());
    }

    private static T CreateDelegate<T>(Type type, string methodName)
        where T : Delegate
    {
        var method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public);
        Assert.NotNull(method);

        return method.CreateDelegate<T>();
    }
}
