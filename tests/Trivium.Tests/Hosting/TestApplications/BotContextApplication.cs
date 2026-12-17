using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Bots;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Hosting.TestApplications;

// ReSharper disable once ClassNeverInstantiated.Global
internal sealed class BotContextApplication : ITriviumApplication
{
    private static readonly MessageRoute _route = new(UpdateKind.Message, "/context");
    private static readonly TriviumRouteTable _table = TriviumRouteTable.Create([_route]);

    internal static BotInfo? Captured { get; private set; }

    public static TriviumRouteTable CreateRouteTable()
    {
        return _table;
    }

    public static IHandlerInvoker CreateHandlerInvoker()
    {
        return new DictionaryHandlerInvoker(
            new Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>>
            {
                [_route.Id] = static (ctx, _) =>
                {
                    var probe = ctx.Services.GetRequiredService<BotPartitionProbe>();

                    Captured = probe.BotInfo;

                    return ValueTask.CompletedTask;
                }
            });
    }

    public static void RegisterServices(IServiceCollection services)
    {
        services.AddScoped<BotPartitionProbe>();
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
        Captured = null;
    }
}
