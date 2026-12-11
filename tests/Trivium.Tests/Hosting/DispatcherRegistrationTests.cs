using Microsoft.Extensions.DependencyInjection;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Hosting.Logging;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class DispatcherRegistrationTests
{
    [Fact]
    public void AddTrivium_RegistersAKeyedDispatcherPerEnabledBot()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTrivium<HealthyApplication>(
            builder => builder
                .AddBot("main", bot => bot.UsePolling().WithToken("100:secret"))
                .AddBot("web", bot => bot.UseWebhook().WithToken("200:secret"))
                .AddBot("off", bot => bot.UseNone()));

        using var provider = services.BuildServiceProvider();

        // Act
        var main = provider.GetRequiredKeyedService<IUpdateDispatcher>("main");
        var web = provider.GetRequiredKeyedService<IUpdateDispatcher>("web");
        var off = provider.GetKeyedService<IUpdateDispatcher>("off");

        // Assert
        Assert.IsType<TriviumDispatcher>(main);
        Assert.IsType<TriviumDispatcher>(web);
        Assert.NotSame(main, web);
        Assert.Null(off);
    }

    [Fact]
    public void AddTrivium_RegistersTheDefaultErrorHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        using var provider = services.BuildServiceProvider();

        // Act
        var handler = provider.GetRequiredService<IUpdateErrorHandler>();

        // Assert
        Assert.IsType<LoggingUpdateErrorHandler>(handler);
    }

    [Fact]
    public void AddTrivium_KeepsACustomErrorHandler()
    {
        // Arrange
        var custom = new ProbeErrorHandler();
        var services = new ServiceCollection();
        services.AddSingleton<IUpdateErrorHandler>(custom);
        services.AddLogging();
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        using var provider = services.BuildServiceProvider();

        // Act
        var handler = provider.GetRequiredService<IUpdateErrorHandler>();

        // Assert
        Assert.Same(custom, handler);
    }

    [Fact]
    public async Task AddTrivium_DispatchesAnUpdateThroughTheKeyedDispatcher()
    {
        // Arrange
        RecordingApplication.Reset();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTrivium<RecordingApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredKeyedService<IUpdateDispatcher>("main");

        // Act
        await dispatcher.DispatchAsync(
            new BotId(100),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(1, RecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task AddTrivium_PassesRegisteredGuardsToTheDispatcher()
    {
        // Arrange
        RecordingApplication.Reset();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUpdateGuard, DenyingGuard>();
        services.AddTrivium<RecordingApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredKeyedService<IUpdateDispatcher>("main");

        // Act
        await dispatcher.DispatchAsync(
            new BotId(100),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(0, RecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task AddTrivium_PassesRegisteredMiddlewareToTheDispatcher()
    {
        // Arrange
        RecordingApplication.Reset();
        var middleware = new CountingMiddleware();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IUpdateMiddleware>(middleware);
        services.AddTrivium<RecordingApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        await using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredKeyedService<IUpdateDispatcher>("main");

        // Act
        await dispatcher.DispatchAsync(
            new BotId(100),
            UpdateBuilder.CreateMessage(),
            CancellationToken.None);

        // Assert
        Assert.Equal(1, middleware.Calls);
        Assert.Equal(1, RecordingApplication.InvokedCount);
    }
}
