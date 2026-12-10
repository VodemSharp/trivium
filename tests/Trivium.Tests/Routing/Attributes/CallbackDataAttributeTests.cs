using System.Reflection;
using Trivium.Routing.Attributes;

namespace Trivium.Tests.Routing.Attributes;

public sealed class CallbackDataAttributeTests
{
    [Fact]
    public void CallbackDataAttribute_DefaultsToVersionOne()
    {
        // Act
        var attribute = new CallbackDataAttribute();

        // Assert
        Assert.Equal(1, attribute.Version);
    }

    [Fact]
    public void CallbackDataAttribute_WithExplicitVersion_KeepsIt()
    {
        // Act
        var attribute = new CallbackDataAttribute
        {
            Version = 2
        };

        // Assert
        Assert.Equal(2, attribute.Version);
    }

    [Fact]
    public void CallbackDataAttribute_TargetsClasses()
    {
        // Act
        var usage = typeof(CallbackDataAttribute).GetCustomAttribute<AttributeUsageAttribute>();

        // Assert
        Assert.NotNull(usage);
        Assert.Equal(AttributeTargets.Class, usage.ValidOn);
        Assert.False(usage.AllowMultiple);
    }
}
