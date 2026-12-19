using Microsoft.Extensions.DependencyInjection;
using Trivium.Bots;

namespace Trivium.Tests.Scenarios.Hosting.Registration;

public sealed class BotContextAccessorTests
{
    [Fact]
    public void BotInfo_OutsideAnUpdate_IsNull()
    {
        // Arrange
        using var provider = CreateProvider();
        using var scope = provider.CreateScope();

        // Act
        var accessor = scope.ServiceProvider.GetRequiredService<IBotContextAccessor>();

        // Assert
        Assert.Null(accessor.BotInfo);
    }

    [Fact]
    public void Accessor_IsScopedToEachUpdate()
    {
        // Arrange
        using var provider = CreateProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        // Act
        var firstAccessor = first.ServiceProvider.GetRequiredService<IBotContextAccessor>();
        var secondAccessor = second.ServiceProvider.GetRequiredService<IBotContextAccessor>();

        // Assert
        Assert.NotSame(firstAccessor, secondAccessor);
        Assert.Null(firstAccessor.BotInfo);
        Assert.Null(secondAccessor.BotInfo);
    }

    private static ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();

        services.AddScoped<BotContextAccessor>();
        services.AddScoped<IBotContextAccessor>(
            provider => provider.GetRequiredService<BotContextAccessor>());

        return services.BuildServiceProvider();
    }
}
