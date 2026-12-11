using Microsoft.Extensions.DependencyInjection;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Routing;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class AddTriviumTests
{
    [Fact]
    public void AddTrivium_RegistersTheGeneratedServicesAndOptions()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddTrivium<HealthyApplication>(
            builder => builder
                .AddBot("main", bot => bot.UsePolling().WithToken("100:secret"))
                .AddBot("admin", bot => bot.UseNone()));

        using var provider = services.BuildServiceProvider();

        // Assert
        var table = provider.GetRequiredService<TriviumRouteTable>();
        var route = Assert.Single(table.Routes);

        Assert.True(provider.GetRequiredService<IHandlerInvoker>().CanInvoke(route.Id));
        Assert.NotNull(provider.GetRequiredService<ProbeService>());

        var options = provider.GetRequiredService<TriviumOptions>();

        Assert.Equal(["main", "admin"], options.Bots.Select(static bot => bot.Name));
        Assert.Equal(
            [BotTransport.Polling, BotTransport.None],
            options.Bots.Select(static bot => bot.Transport));
    }

    [Fact]
    public void AddTrivium_WithoutBots_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(_ => { }));

        // Assert
        Assert.Contains("At least one bot", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenABotHasNoTransport_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<HealthyApplication>(builder => builder.AddBot("main", _ => { })));

        // Assert
        Assert.Contains("no transport configured", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenARouteHasNoHandler_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<UnhandledRouteApplication>(
                builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret"))));

        // Assert
        Assert.Contains("has no handler", exception.Message);
    }

    [Fact]
    public void AddTrivium_WhenARouteNamesAnUnknownBot_Throws()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => services.AddTrivium<UnknownBotApplication>(
                builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret"))));

        // Assert
        Assert.Contains("'ghost'", exception.Message);
    }

    [Fact]
    public void AddBot_WhenNameIsEmpty_Throws()
    {
        // Arrange
        var builder = new TriviumBuilder();

        // Act
        var exception = Assert.Throws<ArgumentException>(() => builder.AddBot(" ", _ => { }));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void AddBot_WhenNameIsDuplicate_Throws()
    {
        // Arrange
        var builder = new TriviumBuilder();
        builder.AddBot("main", bot => bot.UsePolling());

        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => builder.AddBot("main", bot => bot.UsePolling()));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }
}
