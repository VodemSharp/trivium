using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Trivium.AspNetCore;

namespace Trivium.Tests.Webhooks;

public sealed class TriviumHealthEndpointExtensionsTests
{
    [Fact]
    public void MapTriviumHealth_ReturnsTheEndpointConventionBuilder()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddHealthChecks();
        using var app = builder.Build();

        // Act
        var endpoint = app.MapTriviumHealth("/ready");

        // Assert
        Assert.NotNull(endpoint);
    }
}
