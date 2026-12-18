using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Trivium.Hosting;
using Trivium.Hosting.RateLimiting;
using Trivium.RateLimiting;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.RateLimiting;

public sealed class AddOutboundRateLimitingTests
{
    [Fact]
    public void AddOutboundRateLimiting_RegistersTheInMemoryLimiter()
    {
        // Arrange
        var services = CreateServices();

        // Act
        services.AddOutboundRateLimiting();

        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.IsType<InMemoryOutboundRateLimiter>(provider.GetRequiredService<IOutboundRateLimiter>());
    }

    [Fact]
    public void AddOutboundRateLimiting_CalledTwice_RegistersOneLimiter()
    {
        // Arrange
        var services = CreateServices();

        // Act
        services.AddOutboundRateLimiting();
        services.AddOutboundRateLimiting();

        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.Single(provider.GetServices<IOutboundRateLimiter>());
    }

    [Fact]
    public void AddOutboundRateLimiting_WithACustomBackend_ReplacesTheInMemoryLimiter()
    {
        // Arrange
        var services = CreateServices();

        // Act
        services.AddOutboundRateLimiting();
        var returned = services.AddOutboundRateLimiting<TestLimiter>();

        using var provider = services.BuildServiceProvider();

        // Assert
        Assert.Same(services, returned);
        Assert.IsType<TestLimiter>(provider.GetRequiredService<IOutboundRateLimiter>());
        Assert.Single(provider.GetServices<IOutboundRateLimiter>());
    }

    [Fact]
    public async Task AddOutboundRateLimiting_UsesTheConfiguredOptionsAndClock()
    {
        // Arrange
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero));
        var services = CreateServices();

        services.AddSingleton<TimeProvider>(clock);
        services.Configure<OutboundRateLimitOptions>(options =>
        {
            options.AggregateLimit = 1;
            options.AggregatePeriod = TimeSpan.FromSeconds(1);
            options.QueueLimit = 0;
        });

        services.AddOutboundRateLimiting();

        await using var provider = services.BuildServiceProvider();
        var limiter = provider.GetRequiredService<IOutboundRateLimiter>();
        var request = new OutboundRequest(new Trivium.Identifiers.BotId(1), "sendMessage");

        // Act
        var first = await limiter.AcquireAsync(request, TestContext.Current.CancellationToken);

        clock.Advance(TimeSpan.FromSeconds(1));

        var second = await limiter.AcquireAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Acquired, second);
    }

    [Fact]
    public void AddOutboundRateLimiting_WhenServicesIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => OutboundRateLimitingServiceCollectionExtensions.AddOutboundRateLimiting(null!));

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

    public sealed class TestLimiter : IOutboundRateLimiter
    {
        public ValueTask<OutboundRateLimitResult> AcquireAsync(OutboundRequest request, CancellationToken ct)
        {
            return ValueTask.FromResult(OutboundRateLimitResult.Acquired);
        }
    }
}
