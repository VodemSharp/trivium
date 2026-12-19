using Telegram.Bot.Types.Enums;
using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class CommandManifestEntryTests
{
    [Fact]
    public void Constructor_SetsTheMetadataAndDefaults()
    {
        // Act
        var entry = new CommandManifestEntry("start", "Start the bot");

        // Assert
        Assert.Equal("start", entry.Command);
        Assert.Equal("Start the bot", entry.Description);
        Assert.Null(entry.Scope);
        Assert.Null(entry.Language);
        Assert.False(entry.Hidden);
        Assert.False(entry.Ephemeral);
    }

    [Fact]
    public void Constructor_NormalizesTheLanguageAndKeepsTheScope()
    {
        // Act
        var entry = new CommandManifestEntry(
            "start",
            "Start the bot",
            BotCommandScopeType.AllGroupChats,
            "DE",
            hidden: false,
            ephemeral: true);

        // Assert
        Assert.Equal(BotCommandScopeType.AllGroupChats, entry.Scope);
        Assert.Equal("de", entry.Language);
        Assert.True(entry.Ephemeral);
    }

    [Fact]
    public void Constructor_HiddenEntryAllowsMissingDescription()
    {
        // Act
        var entry = new CommandManifestEntry("secret", null, hidden: true);

        // Assert
        Assert.True(entry.Hidden);
        Assert.Null(entry.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WhenCommandIsEmpty_Throws(string? command)
    {
        // Act & Assert
        Assert.ThrowsAny<ArgumentException>(() => new CommandManifestEntry(command!, "Description"));
    }

    [Theory]
    [InlineData("/start")]
    [InlineData("Start")]
    [InlineData("start-now")]
    [InlineData("123456789012345678901234567890123")]
    public void Constructor_WhenCommandIsNotAValidTelegramName_Throws(string command)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new CommandManifestEntry(command, "Description"));
    }

    [Fact]
    public void Constructor_WhenVisibleDescriptionIsMissing_Throws()
    {
        // Act & Assert
        Assert.ThrowsAny<ArgumentException>(() => new CommandManifestEntry("start", null));
    }

    [Fact]
    public void Constructor_WhenScopeIsNotDefined_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new CommandManifestEntry("start", "Description", (BotCommandScopeType)99));

        // Assert
        Assert.Equal("scope", exception.ParamName);
    }

    [Theory]
    [InlineData("e")]
    [InlineData("eng")]
    [InlineData("e1")]
    [InlineData("pt-BR")]
    public void Constructor_WhenLanguageIsInvalid_Throws(string language)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => new CommandManifestEntry("start", "Description", language: language));
    }
}
