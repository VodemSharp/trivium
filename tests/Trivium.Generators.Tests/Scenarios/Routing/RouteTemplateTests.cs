using Trivium.Exceptions;
using Trivium.Generators.Routing;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Generators.Tests.Scenarios.Routing;

/// <summary>
/// Keeps the generator's copy of the template rules honest: every verdict is compared with the kernel's own parser and
/// table validation. The generator cannot reference the kernel, so this test is the contract between the two copies.
/// </summary>
public sealed class RouteTemplateTests
{
    [Theory]
    [InlineData("/start", false)]
    [InlineData("/a b", false)]
    [InlineData("/user {id}", false)]
    [InlineData("/a {x} c", false)]
    [InlineData("menu:{id}", true)]
    [InlineData("menu:settings", true)]
    [InlineData("/user {id}-x", false)]
    [InlineData("/{id}", false)]
    [InlineData("/a {x} {x}", false)]
    [InlineData("menu::settings", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void TryCreate_MatchesTheKernel(string text, bool colonSeparated)
    {
        // Act
        var accepted = RouteTemplate.TryCreate(text, ignoreCase: false, colonSeparated, out _, out _);

        // Assert
        Assert.Equal(AcceptsInKernel(text, colonSeparated), accepted);
    }

    [Theory]
    [InlineData("/start", "/help", false)]
    [InlineData("/start", "/start", true)]
    [InlineData("/user {id}", "/user {name}", true)]
    [InlineData("/a {x} c", "/a b {y}", true)]
    [InlineData("/user {id} info", "/user {id} settings", false)]
    public void Overlaps_MatchesTheKernel(string left, string right, bool expected)
    {
        // Arrange
        Assert.True(
            RouteTemplate.TryCreate(left, ignoreCase: false, isColonSeparated: false, out var leftTemplate, out _));

        Assert.True(
            RouteTemplate.TryCreate(right, ignoreCase: false, isColonSeparated: false, out var rightTemplate, out _));

        Assert.NotNull(leftTemplate);
        Assert.NotNull(rightTemplate);

        // Act
        var overlaps = leftTemplate.Overlaps(rightTemplate);

        // Assert
        Assert.Equal(expected, overlaps);
        Assert.Equal(RejectedByKernel(left, right), overlaps);
    }

    private static bool AcceptsInKernel(string text, bool colonSeparated)
    {
        try
        {
            if (colonSeparated)
            {
                _ = new CallbackQueryRoute(text);
            }
            else
            {
                _ = new MessageRoute(UpdateKind.Message, text);
            }

            return true;
        }
        catch (TriviumRoutingException)
        {
            return false;
        }
    }

    private static bool RejectedByKernel(string left, string right)
    {
        try
        {
            _ = TriviumRouteTable.Create(
                [new MessageRoute(UpdateKind.Message, left), new MessageRoute(UpdateKind.Message, right)]);

            return false;
        }
        catch (TriviumRoutingException)
        {
            return true;
        }
    }
}
