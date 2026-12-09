using System.Reflection;
using Trivium.Routing.Attributes;

namespace Trivium.Tests.Routing.Attributes;

public sealed class CommandGroupAttributeTests
{
    [Fact]
    public void CommandGroupAttribute_CarriesTheName()
    {
        // Act
        var attribute = new CommandGroupAttribute("admin");

        // Assert
        Assert.Equal("admin", attribute.Name);
    }

    [Fact]
    public void CommandGroupAttribute_WhenNameIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new CommandGroupAttribute(null!));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void CommandGroupAttribute_TargetsClassesOnce()
    {
        // Act
        var usage = typeof(CommandGroupAttribute).GetCustomAttribute<AttributeUsageAttribute>();

        // Assert
        Assert.NotNull(usage);
        Assert.Equal(AttributeTargets.Class, usage.ValidOn);
        Assert.False(usage.AllowMultiple);
    }
}
