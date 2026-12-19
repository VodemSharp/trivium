namespace Trivium.Sample.Tests.Fixtures;

[CollectionDefinition(Name)]
public sealed class PersistenceCollectionDefinition : ICollectionFixture<PersistenceFixture>
{
    public const string Name = "Persistence";
}
