using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class RouteMatcherTests
{
    [Fact]
    public void Match_WhenTheKindDoesNotMatch_ReturnsNull()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "/start");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheTemplateEqualsTheText_IsExact()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
        Assert.Equal(RouteMatchQuality.Exact, match.Quality);
        Assert.True(match.Arguments.IsEmpty);
        Assert.Equal(0, match.Parameters.Count);
    }

    [Fact]
    public void Match_WhenTheTextHasArguments_IsPrefix()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start now  1");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(RouteMatchQuality.Prefix, match.Quality);
        Assert.Equal("now  1", match.Arguments.Raw);
        Assert.Equal(2, match.Arguments.Count);
    }

    [Fact]
    public void Match_WhenTheInputHasExtraWhitespace_IsExact()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "  /start\t");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
        Assert.Equal(RouteMatchQuality.Exact, match.Quality);
    }

    [Fact]
    public void Match_WhenTheInputHasExtraWhitespaceAroundArguments_IsPrefix()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, " \t/start   now  ");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(RouteMatchQuality.Prefix, match.Quality);
        Assert.Equal("now", match.Arguments.Raw);
        Assert.Equal(1, match.Arguments.Count);
    }

    [Fact]
    public void Match_WhenTheTextContinuesTheSegment_DoesNotMatch()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/startle");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheSegmentCarriesExtraPunctuation_DoesNotMatch()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start.");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTwoTemplatesMatch_ChoosesTheOneWithMoreLiterals()
    {
        // Arrange
        var generic = new MessageRoute(UpdateKind.Message, "/move {direction}");
        var specific = new MessageRoute(UpdateKind.Message, "/move north {steps}");
        var matcher = CreateMatcher(generic, specific);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/move north 3");

        // Assert
        Assert.NotNull(match);
        Assert.Same(specific, match.Route);
        Assert.True(match.Parameters.TryGet("steps", out var steps));
        Assert.Equal("3", steps);
    }

    [Fact]
    public void Match_WhenTheLongerTemplateWins_CapturesEverySegment()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/move {direction} {steps}");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/move north 3 now");

        // Assert
        Assert.NotNull(match);
        Assert.True(match.Parameters.TryGet("direction", out var direction));
        Assert.True(match.Parameters.TryGet("steps", out var steps));
        Assert.Equal("north", direction);
        Assert.Equal("3", steps);
        Assert.Equal("now", match.Arguments.Raw);
    }

    [Fact]
    public void Match_WhenACallbackTemplateCaptures_ExposesTheParameter()
    {
        // Arrange
        var route = new CallbackQueryRoute("menu:{section}");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:settings");

        // Assert
        Assert.NotNull(match);
        Assert.True(match.Parameters.TryGet("section", out var section));
        Assert.Equal("settings", section);
        Assert.True(match.Arguments.IsEmpty);
    }

    [Fact]
    public void Match_WhenACallbackTemplateHasSeveralCaptures_CapturesEach()
    {
        // Arrange
        var route = new CallbackQueryRoute("menu:{section}:{action}");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:settings:edit");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(2, match.Parameters.Count);
        Assert.True(match.Parameters.TryGet("section", out var section));
        Assert.True(match.Parameters.TryGet("action", out var action));
        Assert.Equal("settings", section);
        Assert.Equal("edit", action);
    }

    [Fact]
    public void Match_WhenAParameterWasNotCaptured_TryGetReturnsFalse()
    {
        // Arrange
        var matcher = CreateMatcher(new CallbackQueryRoute("menu:{section}"));

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:settings");

        // Assert
        Assert.NotNull(match);
        Assert.False(match.Parameters.TryGet("other", out _));
    }

    [Fact]
    public void Match_WhenAnInlineQueryMatches_CapturesTheTerm()
    {
        // Arrange
        var route = new InlineQueryRoute("search {term}");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.InlineQuery, "search cats");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
        Assert.True(match.Parameters.TryGet("term", out var term));
        Assert.Equal("cats", term);
    }

    [Fact]
    public void Match_WhenTheCallbackHasExtraSegments_DoesNotMatch()
    {
        // Arrange
        var matcher = CreateMatcher(new CallbackQueryRoute("menu:{section}"));

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:settings:edit");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheCallbackHasFewerSegments_DoesNotMatch()
    {
        // Arrange
        var matcher = CreateMatcher(new CallbackQueryRoute("menu:{section}:{action}"));

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:settings");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenACaptureWouldBeEmpty_DoesNotMatch()
    {
        // Arrange
        var matcher = CreateMatcher(new CallbackQueryRoute("menu:{section}"));

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu:");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheRouteIgnoresCase_Matches()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/START", ignoreCase: true);
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
    }

    [Fact]
    public void Match_WhenTheRouteIsCaseSensitive_DoesNotMatchDifferentCase()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/Start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenMentionIsThisBot_StripsTheMention()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start@TestBot now");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(RouteMatchQuality.Prefix, match.Quality);
        Assert.Equal("now", match.Arguments.Raw);
    }

    [Fact]
    public void Match_WhenMentionAndExtraWhitespaceAreCombined_TrimsTheArguments()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start@TestBot    now   next");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(RouteMatchQuality.Prefix, match.Quality);
        Assert.Equal("now   next", match.Arguments.Raw);
        Assert.Equal(["now", "next"], match.Arguments.Values);
    }

    [Fact]
    public void Match_WhenMentionIsThisBotAndNothingFollows_IsExact()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start@testbot");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(RouteMatchQuality.Exact, match.Quality);
    }

    [Fact]
    public void Match_WhenMentionIsAnotherBot_ReturnsNull()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"), new FallbackRoute());

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start@OtherBot");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenNoUsernameIsConfigured_TreatsAMentionAsAnotherBots()
    {
        // Arrange
        var table = TriviumRouteTable.Create([new MessageRoute(UpdateKind.Message, "/start")]);
        var matcher = new RouteMatcher(table);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start@TestBot");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenNoTemplateMatches_UsesTheDefaultForTheKind()
    {
        // Arrange
        var fallbackRoute = new FallbackRoute();
        var defaultRoute = new DefaultRoute(UpdateKind.Message);
        var matcher = CreateMatcher(fallbackRoute, defaultRoute);

        // Act
        var match = matcher.Match(UpdateKind.Message, "hello");

        // Assert
        Assert.NotNull(match);
        Assert.Same(defaultRoute, match.Route);
        Assert.Equal(RouteMatchQuality.Default, match.Quality);
    }

    [Fact]
    public void Match_WhenTheKindHasNoRoute_UsesTheFallback()
    {
        // Arrange
        var fallbackRoute = new FallbackRoute();
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"), fallbackRoute);

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu");

        // Assert
        Assert.NotNull(match);
        Assert.Same(fallbackRoute, match.Route);
        Assert.Equal(RouteMatchQuality.Fallback, match.Quality);
    }

    [Fact]
    public void Match_WhenNothingMatches_ReturnsNull()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenNothingMatchesAndTextIsMissing_ReturnsNull()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Message, text: null);

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenKindIsUnknownAndNoFallbackExists_ReturnsNull()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.Unknown, text: null);

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenKindIsUnknownAndFallbackExists_ReturnsTheFallback()
    {
        // Arrange
        var fallback = new FallbackRoute();
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"), fallback);

        // Act
        var match = matcher.Match(UpdateKind.Unknown, text: null);

        // Assert
        Assert.NotNull(match);
        Assert.Same(fallback, match.Route);
        Assert.Equal(RouteMatchQuality.Fallback, match.Quality);
    }

    [Fact]
    public void Match_WhenKindIsUnknownAndFallbackIsScopedToAnotherBot_ReturnsNull()
    {
        // Arrange
        var fallback = new FallbackRoute
        {
            Bots = ["other"]
        };

        var matcher = CreateBotMatcher("main", fallback);

        // Act
        var match = matcher.Match(UpdateKind.Unknown, text: null);

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheRouteBelongsToAnotherKind_DoesNotMatch()
    {
        // Arrange
        var matcher = CreateMatcher(new MessageRoute(UpdateKind.Message, "/start"));

        // Act
        var match = matcher.Match(UpdateKind.ChannelPost, "/start");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheRouteServesTheBot_Matches()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var matcher = CreateBotMatcher("main", route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
    }

    [Fact]
    public void Match_WhenTheRouteServesAnotherBot_ReturnsNull()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var matcher = CreateBotMatcher("admin", route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheRouteIsScopedAndNoBotNameIsConfigured_ReturnsNull()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start")
        {
            Bots = ["main"]
        };

        var matcher = new RouteMatcher(TriviumRouteTable.Create([route]));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenTheRouteIsUnscoped_MatchesEveryBot()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");
        var matcher = CreateBotMatcher("main", route);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
    }

    [Fact]
    public void Match_WhenTwoExactRoutesServeDifferentBots_SelectsTheRightOne()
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

        var matcher = CreateBotMatcher("admin", main, admin);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/start");

        // Assert
        Assert.NotNull(match);
        Assert.Same(admin, match.Route);
    }

    [Fact]
    public void Match_WhenASpecificRouteServesAnotherBot_UsesTheLessSpecificOne()
    {
        // Arrange
        var specific = new MessageRoute(UpdateKind.Message, "/move north {steps}")
        {
            Bots = ["main"]
        };

        var generic = new MessageRoute(UpdateKind.Message, "/move {direction}");
        var matcher = CreateBotMatcher("admin", specific, generic);

        // Act
        var match = matcher.Match(UpdateKind.Message, "/move north 2");

        // Assert
        Assert.NotNull(match);
        Assert.Same(generic, match.Route);
    }

    [Fact]
    public void Match_WhenTheDefaultIsScoped_SelectsTheBotsDefault()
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

        var matcher = CreateBotMatcher("admin", main, admin);

        // Act
        var match = matcher.Match(UpdateKind.Message, "hello");

        // Assert
        Assert.NotNull(match);
        Assert.Same(admin, match.Route);
        Assert.Equal(RouteMatchQuality.Default, match.Quality);
    }

    [Fact]
    public void Match_WhenTheFallbackIsScoped_SelectsTheBotsFallback()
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

        var matcher = CreateBotMatcher("admin", main, admin);

        // Act
        var match = matcher.Match(UpdateKind.CallbackQuery, "menu");

        // Assert
        Assert.NotNull(match);
        Assert.Same(admin, match.Route);
        Assert.Equal(RouteMatchQuality.Fallback, match.Quality);
    }

    [Fact]
    public void Match_WhenWidgetQueryDataMatchesTemplate_CapturesSegments()
    {
        // Arrange
        var route = new WidgetQueryRoute("date:select:{date}");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.WidgetQuery, "date:select:2026-12-24");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
        Assert.True(match.Parameters.TryGet("date", out var date));
        Assert.Equal("2026-12-24", date);
    }

    [Fact]
    public void Match_WhenWidgetQueryDataHasExtraSegments_DoesNotMatchTemplate()
    {
        // Arrange
        var matcher = CreateMatcher(new WidgetQueryRoute("date:select:{date}"));

        // Act
        var match = matcher.Match(UpdateKind.WidgetQuery, "date:select:2026:12:24");

        // Assert
        Assert.Null(match);
    }

    [Fact]
    public void Match_WhenWidgetQueryTemplateIsMostSpecific_ChoosesIt()
    {
        // Arrange
        var generic = new WidgetQueryRoute("date:{action}");
        var specific = new WidgetQueryRoute("date:select:{date}");
        var matcher = CreateMatcher(generic, specific);

        // Act
        var match = matcher.Match(UpdateKind.WidgetQuery, "date:select:2026-12-24");

        // Assert
        Assert.NotNull(match);
        Assert.Same(specific, match.Route);
    }

    [Fact]
    public void Match_WhenWidgetQueryDataMatchesNoTemplate_UsesTheDefaultRoute()
    {
        // Arrange
        var template = new WidgetQueryRoute("date:confirm");
        var defaultRoute = new DefaultRoute(UpdateKind.WidgetQuery);
        var matcher = CreateMatcher(template, defaultRoute);

        // Act
        var match = matcher.Match(UpdateKind.WidgetQuery, "date:other");

        // Assert
        Assert.NotNull(match);
        Assert.Same(defaultRoute, match.Route);
        Assert.Equal(RouteMatchQuality.Default, match.Quality);
    }

    [Fact]
    public void Match_WhenWidgetQueryTemplateIsForAnotherKind_DoesNotMatch()
    {
        // Arrange
        var callbackRoute = new CallbackQueryRoute("date:{action}");
        var widgetRoute = new WidgetQueryRoute("date:{action}");
        var matcher = CreateMatcher(callbackRoute, widgetRoute);

        // Act
        var callbackMatch = matcher.Match(UpdateKind.CallbackQuery, "date:select");
        var widgetMatch = matcher.Match(UpdateKind.WidgetQuery, "date:select");

        // Assert
        Assert.NotNull(callbackMatch);
        Assert.Same(callbackRoute, callbackMatch.Route);
        Assert.NotNull(widgetMatch);
        Assert.Same(widgetRoute, widgetMatch.Route);
    }

    [Fact]
    public void Match_WhenSharedWidgetQueryDataMatchesTemplate_CapturesSegments()
    {
        // Arrange
        var route = new SharedWidgetQueryRoute("share:{id}");
        var matcher = CreateMatcher(route);

        // Act
        var match = matcher.Match(UpdateKind.SharedWidgetQuery, "share:42");

        // Assert
        Assert.NotNull(match);
        Assert.Same(route, match.Route);
        Assert.True(match.Parameters.TryGet("id", out var id));
        Assert.Equal("42", id);
    }

    private static RouteMatcher CreateMatcher(params Route[] routes)
    {
        var table = TriviumRouteTable.Create(routes);

        return new RouteMatcher(table, botUsername: "TestBot");
    }

    private static RouteMatcher CreateBotMatcher(string botName, params Route[] routes)
    {
        var table = TriviumRouteTable.Create(routes);

        return new RouteMatcher(table, botName, "TestBot");
    }
}
