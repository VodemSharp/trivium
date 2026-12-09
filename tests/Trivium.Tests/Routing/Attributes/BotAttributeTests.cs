using System.Reflection;
using Trivium.Routing.Attributes;

namespace Trivium.Tests.Routing.Attributes;

public sealed class BotAttributeTests
{
    [Fact]
    public void BotAttribute_CarriesTheName()
    {
        // Act
        var attribute = new BotAttribute("main");

        // Assert
        Assert.Equal("main", attribute.Name);
    }

    [Fact]
    public void BotAttribute_WhenNameIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new BotAttribute(null!));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void BotAttribute_TargetsMethodsAndClassesAndRepeats()
    {
        // Act
        var usage = typeof(BotAttribute).GetCustomAttribute<AttributeUsageAttribute>();

        // Assert
        Assert.NotNull(usage);
        Assert.Equal(AttributeTargets.Class | AttributeTargets.Method, usage.ValidOn);
        Assert.True(usage.AllowMultiple);
    }
}
