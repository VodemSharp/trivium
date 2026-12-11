using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting.Configuration;

namespace Trivium.Tests.Hosting;

public sealed class CommandSyncOptionsTests
{
    [Fact]
    public void Constructor_WhenScopesAreEmpty_UsesTheDefaultScope()
    {
        // Act
        var options = new CommandSyncOptions(CommandSyncMode.Replace);

        // Assert
        var scope = Assert.Single(options.Scopes);

        Assert.Equal(CommandSyncMode.Replace, options.Mode);
        Assert.Equal(BotCommandScopeType.Default, scope.Type);
    }

    [Fact]
    public void Constructor_WhenScopesAreNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new CommandSyncOptions(CommandSyncMode.Replace, null!));

        // Assert
        Assert.Equal("scopes", exception.ParamName);
    }

    [Fact]
    public void BotBuilder_WhenCommandSyncIsNotConfigured_IsDisabled()
    {
        // Act
        var builder = new BotBuilder();

        // Assert
        Assert.Equal(CommandSyncMode.None, builder.CommandSync.Mode);
    }

    [Fact]
    public void WithCommandSync_WhenCalled_StoresTheModeAndScopes()
    {
        // Arrange
        var builder = new BotBuilder();
        var scope = BotCommandScope.AllGroupChats();

        // Act
        builder.WithCommandSync(CommandSyncMode.MissingOnly, scope);

        // Assert
        Assert.Equal(CommandSyncMode.MissingOnly, builder.CommandSync.Mode);
        Assert.Same(scope, Assert.Single(builder.CommandSync.Scopes));
    }

    [Fact]
    public void WithCommandSync_WhenScopesAreNull_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => builder.WithCommandSync(CommandSyncMode.Replace, null!));

        // Assert
        Assert.Equal("scopes", exception.ParamName);
    }
}
