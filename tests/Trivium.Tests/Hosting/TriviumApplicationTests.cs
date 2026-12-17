using Telegram.Bot.Types;
using Trivium.Hosting;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class TriviumApplicationTests
{
    [Theory]
    [InlineData("support", "support", "Support command")]
    [InlineData("shop", "shop", "Shop command")]
    [InlineData("main", "start", "Start the bot")]
    public void GetCommands_ReturnsTheCommandsAdvertisedForOneBot(
        string botName,
        string expectedCommand,
        string expectedDescription)
    {
        // Act
        var commands = ReadCommands<CommandSyncApplication>(botName);

        // Assert
        var command = Assert.Single(commands);
        Assert.Equal(expectedCommand, command.Command);
        Assert.Equal(expectedDescription, command.Description);
    }

    private static IReadOnlyList<BotCommand> ReadCommands<TApplication>(string botName)
        where TApplication : ITriviumApplication
    {
        return TApplication.GetCommands(botName);
    }
}
