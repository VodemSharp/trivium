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
internal sealed class HostTestApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/ping");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    private static int _invoked;

    internal static int Invoked => Volatile.Read(ref _invoked);

    internal static void Reset()
    {
        Volatile.Write(ref _invoked, 0);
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
                    Interlocked.Increment(ref _invoked);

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
}
