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
internal sealed class TracedApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/trace")
    {
        Name = "TracedApplication.HandleAsync"
    };

    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    private static int _invokedCount;

    internal static int InvokedCount => Volatile.Read(ref _invokedCount);

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = HandleAsync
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
        Volatile.Write(ref _invokedCount, 0);
    }

    private static async ValueTask HandleAsync(TriviumContext ctx, CancellationToken ct)
    {
        Interlocked.Increment(ref _invokedCount);

        await ctx.SendAsync("Trace value 42.", ct);
    }
}
