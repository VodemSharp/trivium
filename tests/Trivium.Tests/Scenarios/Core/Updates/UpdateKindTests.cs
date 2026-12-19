using Telegram.Bot.Types.Enums;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Updates;

public sealed class UpdateKindTests
{
    [Fact]
    public void UpdateKind_MirrorsEveryUpdateType()
    {
        // Arrange
        var expected = Enum.GetValues<UpdateType>()
            .Select(type => type.ToString())
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Act
        var actual = Enum.GetValues<UpdateKind>()
            .Select(kind => kind.ToString())
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ToUpdateKind_MapsEveryValueToTheSameName()
    {
        // Arrange
        var expected = Enum.GetValues<UpdateType>()
            .Select(type => type.ToString())
            .ToArray();

        // Act
        var actual = Enum.GetValues<UpdateType>()
            .Select(type => type.ToUpdateKind().ToString())
            .ToArray();

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ToUpdateKind_MapsUnrecognizedValuesToUnknown()
    {
        // Act
        var kind = ((UpdateType)int.MaxValue).ToUpdateKind();

        // Assert
        Assert.Equal(UpdateKind.Unknown, kind);
    }
}
