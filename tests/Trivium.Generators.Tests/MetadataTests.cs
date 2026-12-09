using Trivium.Generators.Handlers;

namespace Trivium.Generators.Tests;

public sealed class MetadataTests
{
    private static readonly UpdateKind[] _routable =
    [
        .. Enum.GetValues<UpdateKind>().Where(static kind => kind != UpdateKind.Unknown)
    ];

    [Fact]
    public void GeneratorUpdateKind_MatchesTheKernel()
    {
        // Arrange
        var kernel = Enum.GetValues<Trivium.Updates.UpdateKind>();
        var generator = Enum.GetValues<UpdateKind>();

        // Assert
        Assert.Equal(kernel.Length, generator.Length);
        Assert.All(kernel, kind =>
        {
            var mirrored = (UpdateKind)(int)kind;

            Assert.Equal(kind.ToString(), mirrored.ToString());
        });
    }

    [Fact]
    public void PayloadMap_CoversEveryRoutableKind()
    {
        // Assert
        Assert.All(_routable, kind => Assert.NotNull(kind.GetPayloadTypeName()));
    }

    [Fact]
    public void AttributeMap_CoversEveryRoutableKindWithADistinctName()
    {
        // Act
        var names = _routable.Select(static kind => kind.GetAttributeName()).ToArray();

        // Assert
        Assert.All(names, Assert.NotNull);
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void UpdateHandlerAttributeName_MatchesTheKernel()
    {
        // Assert
        Assert.Equal("Trivium.Routing.Attributes.UpdateHandlerAttribute", UpdateKindExtensions.UpdateHandlerAttribute);
    }
}
