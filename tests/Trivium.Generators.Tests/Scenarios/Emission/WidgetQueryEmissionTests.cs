using System.Reflection;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class WidgetQueryEmissionTests
{
    private const string Source = """
        using System.Collections.Generic;

        [BotController]
        internal static class SampleController
        {
            internal static readonly List<string> Calls = [];

            [WidgetQuery("date:select:{date}")]
            public static Task Select(TriviumContext ctx)
            {
                var found = ctx.Parameters.TryGet("date", out var date);
                Calls.Add("select:" + found + ":" + date);

                return Task.CompletedTask;
            }

            [WidgetQuery("date:confirm")]
            public static Task Confirm()
            {
                Calls.Add("confirm");

                return Task.CompletedTask;
            }

            [WidgetQuery]
            public static Task Unknown()
            {
                Calls.Add("unknown");

                return Task.CompletedTask;
            }

            [SharedWidgetQuery("share:{id}")]
            public static Task Shared(TriviumContext ctx)
            {
                var found = ctx.Parameters.TryGet("id", out var id);
                Calls.Add("shared:" + found + ":" + id);

                return Task.CompletedTask;
            }
        }

        internal static class Probe
        {
            internal static string TakeCalls()
            {
                var result = string.Join("|", SampleController.Calls);
                SampleController.Calls.Clear();

                return result;
            }
        }
        """;

    [Fact]
    public void GeneratedTable_EmitsWidgetQueryRoutes()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [WidgetQuery("date:select:{date}", IgnoreCase = true)]
                public static Task Select()
                {
                    return Task.CompletedTask;
                }

                [SharedWidgetQuery("share:{id}")]
                public static Task Shared()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumRouteTable.g.cs");
        var table = CreateTable(run);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains(
            "new global::Trivium.Routing.SharedWidgetQueryRoute(\"share:{id}\")",
            generated,
            StringComparison.Ordinal);

        Assert.Contains(
            "new global::Trivium.Routing.WidgetQueryRoute(\"date:select:{date}\", ignoreCase: true)",
            generated,
            StringComparison.Ordinal);

        var shared = Assert.IsType<SharedWidgetQueryRoute>(
            table.Routes.Single(route => route.Name == "SampleController.Shared"));

        var widget = Assert.IsType<WidgetQueryRoute>(
            table.Routes.Single(route => route.Name == "SampleController.Select"));

        Assert.Equal("share:{id}", shared.Text);
        Assert.Equal("date:select:{date}", widget.Text);
        Assert.True(widget.IgnoreCase);
    }

    [Fact]
    public async Task GeneratedInvoker_RoutesWidgetQueryDataAndPassesCaptures()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var matcher = new RouteMatcher(table);
        var takeCalls = CreateProbe<Func<string>>(assembly, "TakeCalls");
        var services = new EmptyServiceProvider();

        // Act
        var calls = new List<string>();

        (Update Update, UpdateKind Kind)[] updates =
        [
            (UpdateBuilder.CreateWidgetQuery("date:select:2026-12-24"), UpdateKind.WidgetQuery),
            (UpdateBuilder.CreateWidgetQuery("date:confirm"), UpdateKind.WidgetQuery),
            (UpdateBuilder.CreateWidgetQuery("date:other"), UpdateKind.WidgetQuery),
            (UpdateBuilder.CreateSharedWidgetQuery("share:42"), UpdateKind.SharedWidgetQuery)
        ];

        foreach (var item in updates)
        {
            var data = item.Kind == UpdateKind.WidgetQuery
                ? item.Update.WidgetQuery?.Data
                : item.Update.SharedWidgetQuery?.Data;

            var match = matcher.Match(item.Kind, data);

            Assert.NotNull(match);

            var context = CreateContext(item.Update, services, match);

            await invoker.InvokeAsync(match.Route.Id, context, CancellationToken.None);

            calls.Add(takeCalls());
        }

        // Assert
        Assert.Equal(
            [
                "select:True:2026-12-24",
                "confirm",
                "unknown",
                "shared:True:42"
            ],
            calls);
    }

    private static Assembly BuildAssembly(GeneratorRun run)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return Assembly.Load(stream.ToArray());
    }

    private static TriviumRouteTable CreateTable(GeneratorRun run)
    {
        return CreateTable(BuildAssembly(run));
    }

    private static TriviumRouteTable CreateTable(Assembly assembly)
    {
        var provider = assembly.GetType("Trivium.Generated.TriviumRouteTableProvider", throwOnError: true);
        Assert.NotNull(provider);

        var method = provider.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        var create = method.CreateDelegate<Func<TriviumRouteTable>>();

        return create();
    }

    private static IHandlerInvoker CreateInvoker(Assembly assembly)
    {
        var type = assembly.GetType("Trivium.Generated.TriviumHandlerInvoker", throwOnError: true);
        Assert.NotNull(type);

        var instance = Activator.CreateInstance(type);

        return Assert.IsType<IHandlerInvoker>(instance, exactMatch: false);
    }

    private static T CreateProbe<T>(Assembly assembly, string methodName)
        where T : Delegate
    {
        var probe = assembly.GetType("Probe", throwOnError: true);
        Assert.NotNull(probe);

        var method = probe.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        return method.CreateDelegate<T>();
    }

    private static TriviumContext CreateContext(
        Update update,
        IServiceProvider services,
        RouteMatch match)
    {
        var envelope = UpdateEnvelope.Create(
            new BotId(1),
            update,
            UpdateSource.InProcess,
            DateTimeOffset.UnixEpoch);

        return new TriviumContext(
            envelope,
            new FakeTelegramBotClient(),
            services,
            CancellationToken.None,
            match);
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            return null;
        }
    }
}
