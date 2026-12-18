using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;

namespace Trivium.Tests.Hosting.Bots;

public sealed class BotRegistryTests
{
    [Fact]
    public void Bots_CannotBeMutatedThroughTheReadOnlyView()
    {
        // Arrange
        var registry = new BotRegistry([CreateDescriptor("main", 100)]);

        // Act
        var bots = Assert.IsAssignableFrom<IList<BotDescriptor>>(registry.Bots);

        // Assert
        Assert.True(bots.IsReadOnly);
        Assert.Throws<NotSupportedException>(() =>
        {
            bots.Add(CreateDescriptor("other", 200));
        });

        Assert.Throws<NotSupportedException>(() =>
        {
            bots[0] = CreateDescriptor("other", 200);
        });
    }

    [Fact]
    public void Bots_WhenTheInputCollectionChanges_KeepsItsSnapshot()
    {
        // Arrange
        var descriptors = new List<BotDescriptor>
        {
            CreateDescriptor("main", 100)
        };

        var registry = new BotRegistry(descriptors);

        // Act
        descriptors.Add(CreateDescriptor("other", 200));

        // Assert
        var bot = Assert.Single(registry.Bots);

        Assert.Equal("main", bot.Name);
    }

    [Fact]
    public void UsernameAliases_CannotBeMutatedThroughTheReadOnlyView()
    {
        // Arrange
        var registry = new BotRegistry([CreateDescriptor("main", 100, ["OldMainBot"])]);
        var aliases = Assert.IsAssignableFrom<IList<string>>(registry.Bots[0].UsernameAliases);

        // Assert
        Assert.True(aliases.IsReadOnly);
        Assert.Throws<NotSupportedException>(() =>
        {
            aliases.Add("NewMainBot");
        });
    }

    private static BotDescriptor CreateDescriptor(string name, long botId, IReadOnlyList<string>? aliases = null)
    {
        return new BotDescriptor(new BotOptions(
            name,
            BotTransport.Polling,
            new BotId(botId),
            $"{botId}:secret",
            $"{name}_bot",
            aliases ?? [],
            new CommandSyncOptions(CommandSyncMode.None), null, null, 3, TimeSpan.FromSeconds(60)));
    }
}
