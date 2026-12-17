using System.Reflection;
using Telegram.Bot.Types.Enums;
using Trivium.Routing.Attributes;

namespace Trivium.Tests.Routing.Attributes;

public sealed class CommandMetadataAttributeTests
{
    [Fact]
    public void CommandDescriptionAttribute_CarriesAndNormalizesTheValues()
    {
        // Act
        var attribute = new CommandDescriptionAttribute("Start the bot")
        {
            Language = " DE "
        };

        // Assert
        Assert.Equal("Start the bot", attribute.Description);
        Assert.Equal("de", attribute.Language);
    }

    [Fact]
    public void CommandDescriptionAttribute_WithoutLanguage_IsTheDefault()
    {
        // Act
        var attribute = new CommandDescriptionAttribute("Start the bot");

        // Assert
        Assert.Null(attribute.Language);
    }

    [Fact]
    public void CommandDescriptionAttribute_WhenDescriptionIsEmpty_Throws()
    {
        // Act & Assert
        Assert.ThrowsAny<ArgumentException>(() => new CommandDescriptionAttribute(" "));
    }

    [Theory]
    [InlineData("e")]
    [InlineData("eng")]
    [InlineData("e1")]
    public void CommandDescriptionAttribute_WhenLanguageIsInvalid_Throws(string language)
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => new CommandDescriptionAttribute("Start the bot")
            {
                Language = language
            });
    }

    [Fact]
    public void CommandDescriptionAttribute_AllowsMultipleDescriptionsOnMethods()
    {
        // Act
        var usage = typeof(CommandDescriptionAttribute).GetCustomAttribute<AttributeUsageAttribute>();

        // Assert
        Assert.NotNull(usage);
        Assert.Equal(AttributeTargets.Method, usage.ValidOn);
        Assert.True(usage.AllowMultiple);
    }

    [Fact]
    public void CommandOrderAttribute_CarriesTheOrder()
    {
        // Act
        var attribute = new CommandOrderAttribute(7);

        // Assert
        Assert.Equal(7, attribute.Order);
    }

    [Fact]
    public void CommandScopeAttribute_CarriesTheTelegramScope()
    {
        // Act
        var attribute = new CommandScopeAttribute(BotCommandScopeType.AllGroupChats);

        // Assert
        Assert.Equal(BotCommandScopeType.AllGroupChats, attribute.Scope);
    }

    [Theory]
    [InlineData(typeof(CommandOrderAttribute))]
    [InlineData(typeof(CommandHiddenAttribute))]
    [InlineData(typeof(CommandScopeAttribute))]
    [InlineData(typeof(CommandEphemeralAttribute))]
    public void MetadataAttributes_TargetMethodsOnce(Type attributeType)
    {
        // Act
        var usage = attributeType.GetCustomAttribute<AttributeUsageAttribute>();

        // Assert
        Assert.NotNull(usage);
        Assert.Equal(AttributeTargets.Method, usage.ValidOn);
        Assert.False(usage.AllowMultiple);
    }
}
