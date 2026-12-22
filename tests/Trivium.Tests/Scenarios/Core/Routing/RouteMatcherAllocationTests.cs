using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class RouteMatcherAllocationTests
{
    [Fact]
    public void Match_WhenNothingMatches_DoesNotAllocate()
    {
        // Arrange
        var table = TriviumRouteTable.Create(
        [
            new MessageRoute(UpdateKind.Message, "/start"),
            new MessageRoute(UpdateKind.Message, "/help {topic}"),
            new CallbackQueryRoute("menu:{id}")
        ]);

        var matcher = new RouteMatcher(table);
        const string text = "/unknown";

        for (var index = 0; index < 100; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 1_000; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Match_WhenTheTableIsEmpty_DoesNotAllocate()
    {
        // Arrange
        var matcher = new RouteMatcher(TriviumRouteTable.Create([]));
        const string text = "/unknown";

        for (var index = 0; index < 100; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 1_000; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Match_WhenTheRoutesHaveNoCaptures_DoesNotAllocate()
    {
        // Arrange
        var table = TriviumRouteTable.Create(
        [
            new MessageRoute(UpdateKind.Message, "/start"),
            new MessageRoute(UpdateKind.Message, "/help")
        ]);

        var matcher = new RouteMatcher(table);
        const string text = "/unknown";

        for (var index = 0; index < 100; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 1_000; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Match_WhenTheSegmentCountFails_DoesNotAllocate()
    {
        // Arrange
        var table = TriviumRouteTable.Create([new MessageRoute(UpdateKind.Message, "/help {topic}")]);
        var matcher = new RouteMatcher(table);
        const string text = "/unknown";

        for (var index = 0; index < 100; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 1_000; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Match_WhenTheRouteIsScopedToAnotherBot_DoesNotAllocate()
    {
        // Arrange
        var table = TriviumRouteTable.Create(
        [
            new MessageRoute(UpdateKind.Message, "/start")
            {
                Bots = ["other"]
            }
        ]);

        var matcher = new RouteMatcher(table, botName: "main");
        const string text = "/unknown";

        for (var index = 0; index < 100; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 1_000; index++)
        {
            _ = matcher.Match(UpdateKind.Message, text);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void Match_WhenWidgetQueryDataMatchesNoTemplate_DoesNotAllocate()
    {
        // Arrange
        var table = TriviumRouteTable.Create(
        [
            new WidgetQueryRoute("date:select:{date}"),
            new SharedWidgetQueryRoute("share:{id}")
        ]);

        var matcher = new RouteMatcher(table);
        const string text = "unknown:data";

        for (var index = 0; index < 100; index++)
        {
            _ = matcher.Match(UpdateKind.WidgetQuery, text);
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 1_000; index++)
        {
            _ = matcher.Match(UpdateKind.WidgetQuery, text);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
    }
}
