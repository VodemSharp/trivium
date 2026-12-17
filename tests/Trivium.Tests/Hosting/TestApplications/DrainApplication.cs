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
internal sealed class DrainApplication : ITriviumApplication
{
    private static readonly ManualResetEventSlim _started = new(false);
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/block");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    private static TaskCompletionSource<bool> _release = CreateSignal();

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (_, ct) => HandleAsync(ct)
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

    internal static void Reset()
    {
        _started.Reset();
        _release = CreateSignal();
    }

    internal static bool WaitForStart(TimeSpan timeout)
    {
        return _started.Wait(timeout);
    }

    internal static void Release()
    {
        _release.TrySetResult(true);
    }

    private static async ValueTask HandleAsync(CancellationToken ct)
    {
        _started.Set();

        await _release.Task.WaitAsync(ct);
    }

    private static TaskCompletionSource<bool> CreateSignal()
    {
        return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
