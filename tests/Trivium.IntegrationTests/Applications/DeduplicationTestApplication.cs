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
internal sealed class DeduplicationTestApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/dedup");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    private static int _invoked;
    private static int _failuresRemaining;
    private static bool _block;
    private static TaskCompletionSource _entered = CreateSignal();
    private static TaskCompletionSource _release = CreateSignal();

    internal static int Invoked => Volatile.Read(ref _invoked);

    internal static Task Entered
    {
        get
        {
            var entered = Volatile.Read(ref _entered);

            return entered.Task;
        }
    }

    internal static void Reset(int failures = 0, bool block = false)
    {
        Volatile.Write(ref _invoked, 0);
        Volatile.Write(ref _failuresRemaining, failures);
        Volatile.Write(ref _block, block);
        Interlocked.Exchange(ref _entered, CreateSignal());
        Interlocked.Exchange(ref _release, CreateSignal());
    }

    internal static void Release()
    {
        var release = Volatile.Read(ref _release);
        release.TrySetResult();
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
                    Interlocked.Increment(ref _invoked);

                    var entered = Volatile.Read(ref _entered);
                    entered.TrySetResult();

                    if (Volatile.Read(ref _block))
                    {
                        var release = Volatile.Read(ref _release);
                        await release.Task.WaitAsync(ct);
                    }

                    if (Interlocked.Decrement(ref _failuresRemaining) >= 0)
                    {
                        throw new InvalidOperationException("dedup test failure");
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

    private static TaskCompletionSource CreateSignal()
    {
        return new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
