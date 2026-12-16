namespace Trivium.Sample.Tests.Persistence;

[CollectionDefinition(Name)]
public sealed class PersistenceCollectionDefinition : ICollectionFixture<PersistenceFixture>
{
    public const string Name = "Persistence";
}
