using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Telemetry;
using Trivium.Identifiers;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class BotRegistrationTests
{
    [Fact]
    public void AddTrivium_DerivesTheBotIdAndRegistersKeyedClients()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTrivium<HealthyApplication>(
            builder => builder
                .AddBot("main", bot => bot.UsePolling().WithToken("100:secret"))
                .AddBot("admin", bot => bot.UseNone().WithToken("200:secret"))
                .AddBot("spare", bot => bot.UseNone()));

        using var provider = services.BuildServiceProvider();

        // Assert
        var registry = provider.GetRequiredService<IBotRegistry>();

        Assert.Equal(["main", "admin", "spare"], registry.Bots.Select(static bot => bot.Name));
        Assert.True(registry.TryFindByName("main", out var main));
        Assert.NotNull(main);
        Assert.Equal(new BotId(100), main.BotId);
        Assert.True(registry.TryFindByName("admin", out var admin));
        Assert.NotNull(admin);
        Assert.Equal(new BotId(200), admin.BotId);
        Assert.True(registry.TryFindByName("spare", out var spare));
        Assert.NotNull(spare);
        Assert.Null(spare.BotId);
        Assert.True(registry.TryFindById(new BotId(100), out var byId));
        Assert.Same(main, byId);
        Assert.IsType<InstrumentedTelegramBotClient>(provider.GetRequiredKeyedService<ITelegramBotClient>("main"));
        Assert.Null(provider.GetKeyedService<ITelegramBotClient>("admin"));
        Assert.Null(provider.GetKeyedService<ITelegramBotClient>("spare"));
    }

    [Fact]
    public void AddTrivium_WhenAnEnabledBotHasNoToken_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(
                builder => builder.AddBot("main", bot => bot.UsePolling())));

        // Assert
        Assert.Contains("no token configured", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenTheTokenHasNoSecret_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(
                builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:"))));

        // Assert
        Assert.Contains("malformed token", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenTheTokenPrefixIsNotNumeric_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(
                builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("bot:secret"))));

        // Assert
        Assert.Contains("positive number", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenTheTokenPrefixIsNotPositive_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(
                builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("0:secret"))));

        // Assert
        Assert.Contains("positive number", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenTwoBotsShareATokenId_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(
                builder => builder
                    .AddBot("main", bot => bot.UsePolling().WithToken("100:first"))
                    .AddBot("other", bot => bot.UsePolling().WithToken("100:second"))));

        // Assert
        Assert.Contains("same token id 100", exception.Message);
    }

    [Fact]
    public void WithToken_WhenTheTokenIsEmpty_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentException>(() => builder.WithToken(" "));

        // Assert
        Assert.Equal("token", exception.ParamName);
    }

    [Fact]
    public void AddTrivium_StoresTheCanonicalUsernameAndAliases()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("@MainBot")
                    .WithUsernameAlias("OldMainBot")));

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IBotRegistry>();

        // Assert
        Assert.True(registry.TryFindByName("main", out var main));
        Assert.NotNull(main);
        Assert.Equal("MainBot", main.Username);
        Assert.Equal(["OldMainBot"], main.UsernameAliases);
    }

    [Fact]
    public void AddTrivium_WhenAnAliasEqualsTheUsername_DropsIt()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("MainBot")
                    .WithUsernameAlias("mainbot")));

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IBotRegistry>();

        // Assert
        Assert.True(registry.TryFindByName("main", out var main));
        Assert.NotNull(main);
        Assert.Empty(main.UsernameAliases);
    }

    [Fact]
    public void WithUsername_WhenTheUsernameHasWhitespace_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentException>(() => builder.WithUsername("Bad Bot"));

        // Assert
        Assert.Equal("username", exception.ParamName);
    }

    [Fact]
    public void WithUsernameAlias_WhenTheAliasHasWhitespace_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentException>(() => builder.WithUsernameAlias("Bad Alias"));

        // Assert
        Assert.Equal("alias", exception.ParamName);
    }

    [Fact]
    public void BotRegistry_WhenNothingMatches_ReturnsFalse()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IBotRegistry>();

        // Act
        var foundByName = registry.TryFindByName("ghost", out var byName);
        var foundById = registry.TryFindById(new BotId(999), out var byId);

        // Assert
        Assert.False(foundByName);
        Assert.Null(byName);
        Assert.False(foundById);
        Assert.Null(byId);
    }
}
