using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.IntegrationTests.Applications;

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class QueueTestApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/ping");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    private static TaskCompletionSource _entered = NewSignal();
    private static TaskCompletionSource _release = NewSignal();
    private static TaskCompletionSource _completed = NewSignal();
    private static int _invoked;

    internal static Task Entered => _entered.Task;
    internal static Task Completed => _completed.Task;
    internal static int Invoked => Volatile.Read(ref _invoked);

    internal static void Reset()
    {
        Volatile.Write(ref _invoked, 0);
        _entered = NewSignal();
        _release = NewSignal();
        _completed = NewSignal();
    }

    internal static void Release()
    {
        _release.TrySetResult();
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
                [_route.Id] = static async (_, ct) =>
                {
                    var invoked = Interlocked.Increment(ref _invoked);

                    _entered.TrySetResult();

                    await _release.Task.WaitAsync(ct);

                    if (invoked >= 2)
                    {
                        _completed.TrySetResult();
                    }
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

    private static TaskCompletionSource NewSignal()
    {
        return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
