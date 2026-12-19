using System.Net;
using Aspire.Hosting.Testing;

namespace Trivium.Sample.Tests.Scenarios.Persistence;

[Collection(PersistenceCollectionDefinition.Name)]
public sealed class PersistenceAppHostTests(PersistenceFixture fixture)
{
    [Fact]
    public async Task AppHost_PersistenceResource_StartsAndServesHealth()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var client = fixture.App.CreateHttpClient("postgres-sample");

        // Act
        using var response = await client.GetAsync("/health", ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
