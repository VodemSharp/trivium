using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Dispatch;

/// <summary>
/// The documented ceiling for a synthetic thousand-route project. The budget sits well above the observed time so it
/// fails on a pathological regression, not on machine noise.
/// </summary>
public sealed class DispatchPerformanceTests
{
    private static readonly TimeSpan _budget = TimeSpan.FromSeconds(2);

    [Fact]
    public async Task Dispatch_WhenTheTableHasAThousandRoutes_StaysUnderTheBudget()
    {
        // Arrange
        var routes = new MessageRoute[1_000];

        for (var index = 0; index < routes.Length; index++)
        {
            routes[index] = new MessageRoute(UpdateKind.Message, $"/command{index}");
        }

        await using var provider = new ServiceCollection().BuildServiceProvider();

        var stopwatch = Stopwatch.StartNew();
        var table = TriviumRouteTable.Create(routes);
        var invoked = false;
        var handlers = table.Routes.ToDictionary(
            static route => route.Id,
            _ => (Func<TriviumContext, CancellationToken, ValueTask>)((_, _) =>
            {
                invoked = true;

                return ValueTask.CompletedTask;
            }));

        var dispatcher = new TriviumDispatcher(
            table,
            new Dictionary<BotId, ITelegramBotClient>
            {
                [new BotId(1)] = new FakeTelegramBotClient()
            },
            new DictionaryHandlerInvoker(handlers),
            provider.GetRequiredService<IServiceScopeFactory>(),
            [],
            []);

        // Act
        await dispatcher.DispatchAsync(
            new BotId(1),
            UpdateBuilder.CreateMessage("/command999"),
            CancellationToken.None);

        stopwatch.Stop();

        // Assert
        Assert.True(invoked);
        Assert.True(
            stopwatch.Elapsed < _budget,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Building and dispatching 1,000 routes took {stopwatch.Elapsed}; the budget is {_budget}."));
    }
}
