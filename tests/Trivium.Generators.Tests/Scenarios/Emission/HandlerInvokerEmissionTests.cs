using System.Reflection;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Generators.Tests.Scenarios.Emission;

public sealed class HandlerInvokerEmissionTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;

        [BotController]
        internal static class SampleController
        {
            internal static readonly List<string> Calls = [];

            [MessageCommand("/start")]
            public static Task Start(TriviumContext ctx, Message message, CommandArguments arguments, CancellationToken ct)
            {
                Calls.Add("SampleController.Start:" + message.Text + ":" + arguments.Raw + ":" + (ct == default));

                return Task.CompletedTask;
            }

            [Poll]
            public static ValueTask Poll(TriviumContext ctx)
            {
                Calls.Add("SampleController.Poll");

                return ValueTask.CompletedTask;
            }

            [CallbackQuery("menu:{id}")]
            public static Task Menu(TriviumContext ctx, CallbackQuery callback, MenuCallback data)
            {
                Calls.Add("SampleController.Menu:" + callback.Data + ":" + data.Id);

                return Task.CompletedTask;
            }
        }

        [BotController]
        internal sealed class InstanceController
        {
            [InlineQuery("gif {query}")]
            public Task Search(InlineQuery query)
            {
                SampleController.Calls.Add("InstanceController.Search:" + query.Query);

                return Task.CompletedTask;
            }
        }

        [CallbackData]
        internal sealed partial record MenuCallback(string Id);

        internal static class Probe
        {
            internal static string Encode(string id)
            {
                return Trivium.Generated.TriviumCallbackDataSerializer.Encode(new MenuCallback(id));
            }

            internal static IServiceProvider CreateServices()
            {
                return new InstanceServiceProvider();
            }

            internal static string TakeCalls()
            {
                var result = string.Join("|", SampleController.Calls);
                SampleController.Calls.Clear();

                return result;
            }
        }

        internal sealed class InstanceServiceProvider : IServiceProvider
        {
            private readonly InstanceController _handlers = new();

            public object? GetService(Type serviceType)
            {
                return serviceType == typeof(InstanceController) ? _handlers : null;
            }
        }
        """;

    private static readonly string[] _handlerNames =
    [
        "InstanceController.Search",
        "SampleController.Menu",
        "SampleController.Poll",
        "SampleController.Start"
    ];

    [Fact]
    public void GeneratedSource_EmitsTheInvoker()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);

        // Act
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumHandlerInvoker.g.cs");

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Contains("namespace Trivium.Generated;", generated);
        Assert.Contains(
            "internal sealed class TriviumHandlerInvoker : global::Trivium.Dispatch.IHandlerInvoker",
            generated);

        Assert.Contains("var updatePayload = ctx.Envelope.Update.Message", generated);
        Assert.Contains(
            "var task = global::SampleController.Start(ctx, updatePayload, ctx.Arguments, ct);",
            generated);

        Assert.Contains(
            "var handler = global::Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions",
            generated);

        Assert.Contains(".GetRequiredService<global::InstanceController>(ctx.Services);", generated);

        Assert.Contains("var updatePayload = ctx.Envelope.Update.InlineQuery", generated);
        Assert.Contains("var task = handler.Search(updatePayload);", generated);
        Assert.Contains(
            "var callbackData = global::Trivium.Generated.TriviumCallbackDataSerializer.TryDecodeMenuCallback(",
            generated);

        Assert.Contains("ctx.Envelope.Update.CallbackQuery?.Data);", generated);
        Assert.Contains("var callbackPayload = callbackData.Payload", generated);
        Assert.Contains("var task = global::SampleController.Menu(ctx, updatePayload, callbackPayload);", generated);

        Assert.Contains("new global::Trivium.Exceptions.CallbackDataDecodeException(", generated);
        Assert.Contains("?? throw new global::Trivium.Exceptions.TriviumInvocationException(", generated);
    }

    [Fact]
    public void GeneratedSource_WhenEveryHandlerIsInvalid_DoesNotAwaitAnything()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                public static void Start()
                {
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var generated = GeneratorTestHost.GetGeneratedSource(run, "TriviumHandlerInvoker.g.cs");

        // Assert
        Assert.Contains("TRIVIUM0004", GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Contains("has no invocable handler", generated);
        Assert.DoesNotContain("async global::System.Threading.Tasks.ValueTask InvokeAsync", generated);
        Assert.DoesNotContain("await task;", generated);
    }

    [Fact]
    public async Task GeneratedInvoker_RoutesEveryTableIdToItsHandler()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var encode = CreateProbe<Func<string, string>>(assembly, "Probe", "Encode");
        var createServices = CreateProbe<Func<IServiceProvider>>(assembly, "Probe", "CreateServices");
        var takeCalls = CreateProbe<Func<string>>(assembly, "Probe", "TakeCalls");
        var encoded = encode("42");

        // Act
        var calls = new List<string>();

        for (var index = 0; index < table.Routes.Count; index++)
        {
            var route = table.Routes[index];
            var match = new RouteMatch(
                route,
                CommandArguments.Parse("alpha beta"),
                RouteParameters.Empty,
                RouteMatchQuality.Exact);

            var context = CreateContext(route, encoded, createServices(), match);

            Assert.True(invoker.CanInvoke(new RouteId(index)));

            await invoker.InvokeAsync(new RouteId(index), context, CancellationToken.None);

            calls.Add(takeCalls());
        }

        // Assert
        Assert.Equal(_handlerNames, table.Routes.Select(static route => route.Name));

        Assert.Equal(
            [
                "InstanceController.Search:gif cat",
                "SampleController.Menu:" + encoded + ":42",
                "SampleController.Poll",
                "SampleController.Start:/start alpha beta:alpha beta:True"
            ],
            calls);
    }

    [Fact]
    public async Task GeneratedInvoker_WhenCallbackDataIsMalformed_ThrowsTypedException()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var route = table.Routes.Single(item => item.Name == "SampleController.Menu");
        var createServices = CreateProbe<Func<IServiceProvider>>(assembly, "Probe", "CreateServices");
        var context = CreateContext(
            new Update
            {
                Id = 1,
                CallbackQuery = new CallbackQuery
                {
                    Id = "callback",
                    From = new User
                    {
                        Id = 2,
                        FirstName = "Ada"
                    },
                    Data = "not json"
                }
            },
            createServices());

        // Act
        var exception = await Assert.ThrowsAsync<CallbackDataDecodeException>(
            async () => await invoker.InvokeAsync(route.Id, context, CancellationToken.None));

        // Assert
        Assert.Equal(CallbackDataDecodeFailure.Malformed, exception.Failure);
        Assert.Same(assembly.GetType("MenuCallback", throwOnError: true), exception.PayloadType);
    }

    [Fact]
    public async Task GeneratedInvoker_WhenTheUpdatePayloadIsMissing_Throws()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var table = CreateTable(assembly);
        var invoker = CreateInvoker(assembly);
        var route = table.Routes.Single(item => item.Name == "SampleController.Start");
        var createServices = CreateProbe<Func<IServiceProvider>>(assembly, "Probe", "CreateServices");
        var context = CreateContext(
            new Update
            {
                Id = 1,
                Poll = new Poll()
            },
            createServices());

        // Act
        var exception = await Assert.ThrowsAsync<TriviumInvocationException>(
            async () => await invoker.InvokeAsync(route.Id, context, CancellationToken.None));

        // Assert
        Assert.Contains("does not carry the Message payload", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GeneratedInvoker_WhenTheRouteHasNoHandler_Throws()
    {
        // Arrange
        var run = GeneratorTestHost.Run(Source);
        var assembly = BuildAssembly(run);
        var invoker = CreateInvoker(assembly);
        var createServices = CreateProbe<Func<IServiceProvider>>(assembly, "Probe", "CreateServices");
        var context = CreateContext(
            new Update
            {
                Id = 1,
                Poll = new Poll()
            },
            createServices());

        // Act
        var canInvoke = invoker.CanInvoke(new RouteId(99));
        var exception = await Assert.ThrowsAsync<TriviumInvocationException>(
            async () => await invoker.InvokeAsync(new RouteId(99), context, CancellationToken.None));

        // Assert
        Assert.False(canInvoke);
        Assert.Contains("no handler", exception.Message, StringComparison.Ordinal);
    }

    private static Assembly BuildAssembly(GeneratorRun run)
    {
        using var stream = new MemoryStream();
        var result = run.Compilation.Emit(stream);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));

        return Assembly.Load(stream.ToArray());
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

    private static T CreateProbe<T>(Assembly assembly, string typeName, string methodName)
        where T : Delegate
    {
        var type = assembly.GetType(typeName, throwOnError: true);
        Assert.NotNull(type);

        var method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(method);

        return method.CreateDelegate<T>();
    }

    private static TriviumContext CreateContext(
        Route route,
        string encoded,
        IServiceProvider services,
        RouteMatch? match = null)
    {
        var update = route switch
        {
            MessageRoute => new Update
            {
                Id = 1,
                Message = new Message
                {
                    Id = 1,
                    Date = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                    Chat = new Chat
                    {
                        Id = 7
                    },
                    From = new User
                    {
                        Id = 2,
                        FirstName = "Ada"
                    },
                    Text = "/start alpha beta"
                }
            },
            CallbackQueryRoute => new Update
            {
                Id = 2,
                CallbackQuery = new CallbackQuery
                {
                    Id = "callback",
                    From = new User
                    {
                        Id = 2,
                        FirstName = "Ada"
                    },
                    Data = encoded
                }
            },
            InlineQueryRoute => new Update
            {
                Id = 3,
                InlineQuery = new InlineQuery
                {
                    Id = "inline",
                    From = new User
                    {
                        Id = 2,
                        FirstName = "Ada"
                    },
                    Query = "gif cat",
                    Offset = string.Empty
                }
            },
            _ => new Update
            {
                Id = 4,
                Poll = new Poll()
            }
        };

        return CreateContext(update, services, match);
    }

    private static TriviumContext CreateContext(Update update, IServiceProvider services, RouteMatch? match = null)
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
}
