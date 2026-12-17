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
        return [];
    }
}
