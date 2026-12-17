using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Hosting.TestApplications;

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class TwoBotApplication : ITriviumApplication
{
    private static readonly MessageRoute _globalRoute = new(UpdateKind.Message, "/global");
    private static readonly MessageRoute _supportRoute = new(UpdateKind.Message, "/support")
    {
        Bots = ["support"]
    };

    private static readonly MessageRoute _shopRoute = new(UpdateKind.Message, "/shop")
    {
        Bots = ["shop"]
    };

    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create(
        [_globalRoute, _supportRoute, _shopRoute]);

    private static readonly ManualResetEventSlim _globalCompleted = new(false);
    private static readonly ManualResetEventSlim _supportOnlyCompleted = new(false);
    private static readonly ManualResetEventSlim _shopOnlyCompleted = new(false);

    private static int _globalCount;
    private static int _supportOnlyCount;
    private static int _shopOnlyCount;
    private static TaskCompletionSource<bool> _supportArrived = CreateSignal();
    private static TaskCompletionSource<bool> _shopArrived = CreateSignal();

    internal static int GlobalCount => Volatile.Read(ref _globalCount);
    internal static int SupportOnlyCount => Volatile.Read(ref _supportOnlyCount);
    internal static int ShopOnlyCount => Volatile.Read(ref _shopOnlyCount);

    internal static void Reset()
    {
        Volatile.Write(ref _globalCount, 0);
        Volatile.Write(ref _supportOnlyCount, 0);
        Volatile.Write(ref _shopOnlyCount, 0);
        _supportArrived = CreateSignal();
        _shopArrived = CreateSignal();
        _globalCompleted.Reset();
        _supportOnlyCompleted.Reset();
        _shopOnlyCompleted.Reset();
    }

    internal static bool WaitForGlobal(TimeSpan timeout)
    {
        return _globalCompleted.Wait(timeout);
    }

    internal static bool WaitForSupportOnly(TimeSpan timeout)
    {
        return _supportOnlyCompleted.Wait(timeout);
    }

    internal static bool WaitForShopOnly(TimeSpan timeout)
    {
        return _shopOnlyCompleted.Wait(timeout);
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
                [_globalRoute.Id] = static (ctx, ct) => HandleGlobalAsync(ctx, ct),
                [_supportRoute.Id] = static (_, _) =>
                {
                    Interlocked.Increment(ref _supportOnlyCount);
                    _supportOnlyCompleted.Set();

                    return ValueTask.CompletedTask;
                },
                [_shopRoute.Id] = static (_, _) =>
                {
                    Interlocked.Increment(ref _shopOnlyCount);
                    _shopOnlyCompleted.Set();

                    return ValueTask.CompletedTask;
                }
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
    }

    public static IReadOnlyList<CommandManifestEntry> GetCommandManifest(string botName)
    {
        return [];
    }

    public static IReadOnlyList<BotCommand> GetCommands(string botName)
    {
        return [];
    }

    public static IReadOnlyList<UpdateType> GetAllowedUpdates(string botName)
    {
        return [UpdateType.Message];
    }

    private static async ValueTask HandleGlobalAsync(TriviumContext ctx, CancellationToken ct)
    {
        if (string.Equals(ctx.BotInfo?.Name, "support", StringComparison.Ordinal))
        {
            _supportArrived.TrySetResult(true);
        }
        else
        {
            _shopArrived.TrySetResult(true);
        }

        await Task.WhenAll(_supportArrived.Task, _shopArrived.Task)
            .WaitAsync(TimeSpan.FromSeconds(5), ct);

        var count = Interlocked.Increment(ref _globalCount);

        if (count == 2)
        {
            _globalCompleted.Set();
        }
    }

    private static TaskCompletionSource<bool> CreateSignal()
    {
        return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
