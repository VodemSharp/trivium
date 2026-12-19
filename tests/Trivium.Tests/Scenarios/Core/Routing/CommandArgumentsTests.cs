using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class CommandArgumentsTests
{
    [Fact]
    public void Parse_WhenRawIsNull_ReturnsEmpty()
    {
        // Act
        var arguments = CommandArguments.Parse(null);

        // Assert
        Assert.Same(CommandArguments.Empty, arguments);
    }

    [Fact]
    public void Parse_WhenRawIsWhitespace_ReturnsEmpty()
    {
        // Act
        var arguments = CommandArguments.Parse("   ");

        // Assert
        Assert.Same(CommandArguments.Empty, arguments);
    }

    [Fact]
    public void Empty_IsEmpty()
    {
        // Assert
        Assert.True(CommandArguments.Empty.IsEmpty);
        Assert.Equal(0, CommandArguments.Empty.Count);
        Assert.Equal(string.Empty, CommandArguments.Empty.Raw);
    }

    [Fact]
    public void Parse_SplitsOnWhitespaceAndTrimsTheRawTail()
    {
        // Act
        var arguments = CommandArguments.Parse("  now  1\t2 ");

        // Assert
        Assert.Equal(3, arguments.Count);
        Assert.Equal(["now", "1", "2"], arguments.Values);
        Assert.Equal("now  1\t2", arguments.Raw);
    }

    [Fact]
    public void Parse_KeepsQuotedTextTogether()
    {
        // Act
        var arguments = CommandArguments.Parse("say \"hello world\"");

        // Assert
        Assert.Equal(2, arguments.Count);
        Assert.Equal("hello world", arguments[1]);
    }

    [Fact]
    public void Parse_HandlesEscapedCharacters()
    {
        // Act
        var arguments = CommandArguments.Parse("\"a \\\"b\\\"\" c");

        // Assert
        Assert.Equal(2, arguments.Count);
        Assert.Equal("a \"b\"", arguments[0]);
        Assert.Equal("c", arguments[1]);
    }

    [Fact]
    public void Parse_KeepsAnEmptyQuotedToken()
    {
        // Act
        var arguments = CommandArguments.Parse("\"\" x");

        // Assert
        Assert.Equal(2, arguments.Count);
        Assert.Equal(string.Empty, arguments[0]);
    }

    [Fact]
    public void Parse_WhenQuotesAreUnbalanced_KeepsTheRestAsOneToken()
    {
        // Act
        var arguments = CommandArguments.Parse("say \"hello world");

        // Assert
        Assert.Equal(2, arguments.Count);
        Assert.Equal("hello world", arguments[1]);
    }

    [Fact]
    public void TryGet_WhenTheTokenParses_ReturnsTheValue()
    {
        // Arrange
        var arguments = CommandArguments.Parse("42");

        // Act
        var parsed = arguments.TryGet<int>(0, out var value);

        // Assert
        Assert.True(parsed);
        Assert.Equal(42, value);
    }

    [Fact]
    public void TryGet_WhenTheTokenIsNotAValue_ReturnsFalse()
    {
        // Arrange
        var arguments = CommandArguments.Parse("forty-two");

        // Act
        var parsed = arguments.TryGet<int>(0, out var value);

        // Assert
        Assert.False(parsed);
        Assert.Equal(0, value);
    }

    [Fact]
    public void TryGet_WhenTheIndexIsOutOfRange_ReturnsFalse()
    {
        // Arrange
        var arguments = CommandArguments.Parse("42");

        // Act
        var parsed = arguments.TryGet<int>(1, out _);

        // Assert
        Assert.False(parsed);
    }
}
