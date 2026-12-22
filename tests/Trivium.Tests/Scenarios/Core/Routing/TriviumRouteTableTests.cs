using Trivium.Exceptions;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class TriviumRouteTableTests
{
    [Fact]
    public void Create_AssignsIdentifiersInDeclarationOrder()
    {
        // Arrange
        var message = new MessageRoute(UpdateKind.Message, "/start");
        var callback = new CallbackQueryRoute("menu");
        var fallback = new FallbackRoute();

        // Act
        var table = TriviumRouteTable.Create([message, callback, fallback]);

        // Assert
        Assert.Equal(0, table.Routes[0].Id.Value);
        Assert.Equal(1, table.Routes[1].Id.Value);
        Assert.Equal(2, table.Routes[2].Id.Value);
    }

    [Fact]
    public void Create_WhenEmpty_ReturnsAnEmptyTable()
    {
        // Act
        var table = TriviumRouteTable.Create([]);

        // Assert
        Assert.Empty(table.Routes);
    }

    [Fact]
    public void Create_RejectsTwoRoutesWithTheSameTemplateForTheSameKind()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [
                    new MessageRoute(UpdateKind.Message, "/start"),
                    new MessageRoute(UpdateKind.Message, "/start")
                ]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_RejectsTemplatesThatDifferOnlyInTheirCaptureNames()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [
                    new MessageRoute(UpdateKind.Message, "/move {a}"),
                    new MessageRoute(UpdateKind.Message, "/move {b}")
                ]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_RejectsTemplatesThatOverlapAtTheSameSpecificity()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [
                    new MessageRoute(UpdateKind.Message, "{first} now"),
                    new MessageRoute(UpdateKind.Message, "start {last}")
                ]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_RejectsCallbackTemplatesThatOverlap()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [new CallbackQueryRoute("menu:{first}"), new CallbackQueryRoute("menu:{second}")]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_RejectsDuplicateTemplateWhenOneIgnoresCase()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [
                    new MessageRoute(UpdateKind.Message, "/start"),
                    new MessageRoute(UpdateKind.Message, "/START", ignoreCase: true)
                ]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_RejectsWidgetQueryTemplatesThatOverlap()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [new WidgetQueryRoute("date:{first}"), new WidgetQueryRoute("date:{second}")]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_AllowsTheSameTemplateForCallbackAndWidgetQueryRoutes()
    {
        // Act
        var table = TriviumRouteTable.Create(
            [new CallbackQueryRoute("date:select"), new WidgetQueryRoute("date:select")]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_AllowsTemplatesWhereOneHasMoreLiterals()
    {
        // Act
        var table = TriviumRouteTable.Create(
            [
                new MessageRoute(UpdateKind.Message, "/move {direction}"),
                new MessageRoute(UpdateKind.Message, "/move north {steps}")
            ]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_AllowsTemplatesWithDifferentSegmentCounts()
    {
        // Act
        var table = TriviumRouteTable.Create(
            [
                new MessageRoute(UpdateKind.Message, "/start"),
                new MessageRoute(UpdateKind.Message, "/start now")
            ]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_AllowsTheSameTemplateForDifferentKinds()
    {
        // Act
        var table = TriviumRouteTable.Create(
            [
                new MessageRoute(UpdateKind.Message, "/start"),
                new MessageRoute(UpdateKind.BusinessMessage, "/start")
            ]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_RejectsTwoDefaultsForTheSameKind()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create(
                [new DefaultRoute(UpdateKind.Message), new DefaultRoute(UpdateKind.Message)]));

        // Assert
        Assert.Contains("default slot for 'Message'", exception.Message);
    }

    [Fact]
    public void Create_RejectsTwoFallbacks()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([new FallbackRoute(), new FallbackRoute()]));

        // Assert
        Assert.Contains("fallback slot", exception.Message);
    }

    [Fact]
    public void Create_PreservesDescriptorMetadata()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "start",
            Tags = ["basic", "public"]
        };

        // Act
        var table = TriviumRouteTable.Create([route]);

        // Assert
        var descriptor = Assert.IsType<MessageRoute>(table.Routes[0]);

        Assert.Equal("start", descriptor.Name);
        Assert.Equal(["basic", "public"], descriptor.Tags);
    }

    [Fact]
    public void Create_WhenDefaultsCollide_UsesTheirNamesInTheMessage()
    {
        // Arrange
        var first = new DefaultRoute(UpdateKind.Message)
        {
            Name = "first"
        };

        var second = new DefaultRoute(UpdateKind.Message)
        {
            Name = "second"
        };

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([first, second]));

        // Assert
        Assert.Contains("'first'", exception.Message);
        Assert.Contains("'second'", exception.Message);
    }

    [Fact]
    public void Create_WhenFallbacksCollide_UsesTheirNamesInTheMessage()
    {
        // Arrange
        var first = new FallbackRoute
        {
            Name = "first"
        };

        var second = new FallbackRoute
        {
            Name = "second"
        };

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([first, second]));

        // Assert
        Assert.Contains("'first'", exception.Message);
        Assert.Contains("'second'", exception.Message);
    }

    [Fact]
    public void Create_WhenTemplatesOverlap_UsesTheirNamesInTheMessage()
    {
        // Arrange
        var first = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "first"
        };

        var second = new MessageRoute(UpdateKind.Message, "/start")
        {
            Name = "second"
        };

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([first, second]));

        // Assert
        Assert.Contains("'first'", exception.Message);
        Assert.Contains("'second'", exception.Message);
    }

    [Fact]
    public void Create_RejectsNullRoute()
    {
        // Act
        Assert.Throws<TriviumRoutingException>(() => TriviumRouteTable.Create([null!]));
    }

    [Fact]
    public void Create_AllowsDefaultsForDifferentKinds()
    {
        // Act
        var table = TriviumRouteTable.Create(
            [new DefaultRoute(UpdateKind.Message), new DefaultRoute(UpdateKind.CallbackQuery)]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_AllowsADefaultNextToATemplateForTheSameKind()
    {
        // Act
        var table = TriviumRouteTable.Create(
            [new MessageRoute(UpdateKind.Message, "/start"), new DefaultRoute(UpdateKind.Message)]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_AllowsTheSameTemplateForDifferentBots()
    {
        // Arrange
        var main = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var admin = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["admin"]
        };

        // Act
        var table = TriviumRouteTable.Create([main, admin]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_RejectsTheSameTemplateWhenOneRouteServesEveryBot()
    {
        // Arrange
        var scoped = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var unscoped = new MessageRoute(UpdateKind.Message, "/start");

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([scoped, unscoped]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_RejectsTheSameTemplateWhenScopesOverlap()
    {
        // Arrange
        var first = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main", "admin"]
        };

        var second = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["admin"]
        };

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([first, second]));

        // Assert
        Assert.Contains("can both match", exception.Message);
    }

    [Fact]
    public void Create_AllowsADefaultPerBot()
    {
        // Arrange
        var main = new DefaultRoute(UpdateKind.Message)
        {
            Bots = ["main"]
        };

        var admin = new DefaultRoute(UpdateKind.Message)
        {
            Bots = ["admin"]
        };

        // Act
        var table = TriviumRouteTable.Create([main, admin]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_RejectsOverlappingDefaults()
    {
        // Arrange
        var scoped = new DefaultRoute(UpdateKind.Message)
        {
            Bots = ["main"]
        };

        var unscoped = new DefaultRoute(UpdateKind.Message);

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([scoped, unscoped]));

        // Assert
        Assert.Contains("both claim the default slot", exception.Message);
    }

    [Fact]
    public void Create_AllowsAFallbackPerBot()
    {
        // Arrange
        var main = new FallbackRoute
        {
            Bots = ["main"]
        };

        var admin = new FallbackRoute
        {
            Bots = ["admin"]
        };

        // Act
        var table = TriviumRouteTable.Create([main, admin]);

        // Assert
        Assert.Equal(2, table.Routes.Count);
    }

    [Fact]
    public void Create_RejectsOverlappingFallbacks()
    {
        // Arrange
        var scoped = new FallbackRoute
        {
            Bots = ["main"]
        };

        var unscoped = new FallbackRoute();

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => TriviumRouteTable.Create([scoped, unscoped]));

        // Assert
        Assert.Contains("both claim the fallback slot", exception.Message);
    }

    [Fact]
    public void Create_RejectsAnEmptyBotName()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = [" "]
        };

        // Act
        var exception = Assert.Throws<TriviumRoutingException>(() => TriviumRouteTable.Create([route]));

        // Assert
        Assert.Contains("empty bot name", exception.Message);
    }
}
