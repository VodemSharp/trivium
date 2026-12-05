using Trivium.Exceptions;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Routing;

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
}
