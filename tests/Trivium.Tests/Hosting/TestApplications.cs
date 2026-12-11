using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Hosting;

internal sealed class ProbeService;

internal sealed class HealthyApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/start");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (_, _) => ValueTask.CompletedTask
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<ProbeService>();
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [];
    }
}

internal sealed class UnhandledRouteApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/start");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>());
    }

    public static void RegisterServices(IServiceCollection services)
    {
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [];
    }
}

internal sealed class UnknownBotApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/start")
    {
        Bots = ["ghost"]
    };

    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (_, _) => ValueTask.CompletedTask
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [];
    }
}

internal sealed class RecordingApplication : ITriviumApplication
{
    private static int _invokedCount;
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/start");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    internal static int InvokedCount => Volatile.Read(ref _invokedCount);

    internal static void Reset()
    {
        Volatile.Write(ref _invokedCount, 0);
    }

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (_, _) =>
                {
                    Interlocked.Increment(ref _invokedCount);

                    return ValueTask.CompletedTask;
                }
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [];
    }
}

internal sealed class ProbeErrorHandler : IUpdateErrorHandler
{
    public ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct)
    {
        return ValueTask.CompletedTask;
    }
}

internal sealed class DenyingGuard : IUpdateGuard
{
    public ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ValueTask.FromResult(GuardResult.Deny("blocked"));
    }
}

internal sealed class CountingMiddleware : IUpdateMiddleware
{
    private int _calls;

    internal int Calls => Volatile.Read(ref _calls);

    public ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline)
    {
        Interlocked.Increment(ref _calls);

        return pipeline(ctx);
    }
}

internal sealed class IdentityRecordingApplication : ITriviumApplication
{
    private static int _invokedCount;
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/start");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    internal static int InvokedCount => Volatile.Read(ref _invokedCount);

    internal static void Reset()
    {
        Volatile.Write(ref _invokedCount, 0);
    }

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (_, _) =>
                {
                    Interlocked.Increment(ref _invokedCount);

                    return ValueTask.CompletedTask;
                }
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [];
    }
}

internal sealed class PollingRecordingApplication : ITriviumApplication
{
    private static int _invokedCount;
    private static readonly ManualResetEventSlim _dispatched = new(false);
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/start");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    internal static int InvokedCount => Volatile.Read(ref _invokedCount);

    internal static void Reset()
    {
        Volatile.Write(ref _invokedCount, 0);
        _dispatched.Reset();
    }

    internal static bool WaitForDispatch(TimeSpan timeout)
    {
        return _dispatched.Wait(timeout);
    }

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (_, _) =>
                {
                    Interlocked.Increment(ref _invokedCount);
                    _dispatched.Set();

                    return ValueTask.CompletedTask;
                }
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [UpdateType.Message];
    }
}
