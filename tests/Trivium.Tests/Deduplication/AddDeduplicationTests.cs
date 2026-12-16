using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Trivium.Deduplication;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Identifiers;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Deduplication;

public sealed class AddDeduplicationTests
{
    [Fact]
    public void AddDeduplication_RegistersTheFilterAndInMemoryBackend()
    {
        // Arrange
        var services = CreateServices();

        // Act
        services.AddDeduplication();

        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.Single(provider.GetServices<IUpdateIngressFilter>().OfType<UpdateDeduplicationFilter>());
        Assert.IsType<InMemoryUpdateDeduplicator>(provider.GetRequiredService<IUpdateDeduplicator>());
        Assert.IsType<UpdateIngress>(provider.GetRequiredService<IUpdateIngress>());
    }

    [Fact]
    public void AddDeduplication_CalledTwice_RegistersOneFilter()
    {
        // Arrange
        var services = CreateServices();

        // Act
        services.AddDeduplication();
        services.AddDeduplication();

        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.Single(provider.GetServices<IUpdateIngressFilter>().OfType<UpdateDeduplicationFilter>());
    }

    [Fact]
    public void AddDeduplication_WithACustomBackend_ReplacesTheInMemoryBackend()
    {
        // Arrange
        var services = CreateServices();

        // Act
        services.AddDeduplication();
        var returned = services.AddDeduplication<TestDeduplicator>();

        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.Same(services, returned);
        Assert.IsType<TestDeduplicator>(provider.GetRequiredService<IUpdateDeduplicator>());
        Assert.Single(provider.GetServices<IUpdateIngressFilter>().OfType<UpdateDeduplicationFilter>());
    }

    [Fact]
    public async Task AddDeduplication_UsesTheConfiguredOptionsAndClock()
    {
        // Arrange
        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);
        var services = CreateServices();

        services.AddSingleton<TimeProvider>(clock);
        services.Configure<DeduplicationOptions>(options =>
        {
            options.Lease = TimeSpan.FromSeconds(10);
            options.Window = TimeSpan.FromMinutes(1);
            options.Capacity = 1;
        });

        services.AddDeduplication();

        await using var provider = services.BuildServiceProvider();
        var deduplicator = provider.GetRequiredService<IUpdateDeduplicator>();

        // Act
        var first = await deduplicator.TryBeginAsync(new BotId(1), new UpdateId(1), CancellationToken.None);

        clock.Advance(TimeSpan.FromSeconds(11));

        var second = await deduplicator.TryBeginAsync(new BotId(1), new UpdateId(1), CancellationToken.None);

        // Assert
        Assert.Equal(DeduplicationResult.Accepted, first);
        Assert.Equal(DeduplicationResult.Accepted, second);
    }

    [Fact]
    public void AddDeduplication_WhenServicesIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => DeduplicationServiceCollectionExtensions
            .AddDeduplication(null!));

        // Assert
        Assert.Equal("services", exception.ParamName);
    }

    private static ServiceCollection CreateServices()
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<HealthyApplication>(builder => builder.AddBot(
            "main",
            bot => bot.UsePolling().WithToken("100:secret")));

        return services;
    }

    public sealed class TestDeduplicator : IUpdateDeduplicator
    {
        public ValueTask<DeduplicationResult> TryBeginAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            return ValueTask.FromResult(DeduplicationResult.Accepted);
        }

        public ValueTask CompleteAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            return ValueTask.CompletedTask;
        }

        public ValueTask AbandonAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            return ValueTask.CompletedTask;
        }
    }
}
