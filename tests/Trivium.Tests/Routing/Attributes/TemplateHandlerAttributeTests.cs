using Trivium.Routing.Attributes;

namespace Trivium.Tests.Routing.Attributes;

public sealed class TemplateHandlerAttributeTests
{
    [Fact]
    public void TemplateHandlerAttribute_IsAbstract()
    {
        // Assert
        Assert.True(typeof(TemplateHandlerAttribute).IsAbstract);
    }

    [Fact]
    public void TemplateHandlerAttribute_IsTheBaseOfTheTextAttributes()
    {
        // Arrange
        Type[] expected =
        [
            typeof(CommandHandlerAttribute),
            typeof(ChannelPostCommandAttribute),
            typeof(EditedChannelPostCommandAttribute),
            typeof(CallbackQueryAttribute),
            typeof(InlineQueryAttribute),
            typeof(GuestMessageAttribute)
        ];

        // Act
        var actual = typeof(TemplateHandlerAttribute).Assembly
            .GetTypes()
            .Where(static type => type.BaseType == typeof(TemplateHandlerAttribute))
            .Select(static type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var expectedNames = expected
            .Select(static type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.Equal(expectedNames, actual);
    }

    [Fact]
    public void CommandHandlerAttribute_IsTheBaseOfTheCommandAttributes()
    {
        // Arrange
        Type[] expected =
        [
            typeof(MessageCommandAttribute),
            typeof(EditedMessageCommandAttribute),
            typeof(BusinessMessageAttribute),
            typeof(EditedBusinessMessageAttribute)
        ];

        // Act
        var actual = typeof(CommandHandlerAttribute).Assembly
            .GetTypes()
            .Where(static type => type.BaseType == typeof(CommandHandlerAttribute))
            .Select(static type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var expectedNames = expected
            .Select(static type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.True(typeof(CommandHandlerAttribute).IsAbstract);
        Assert.Equal(expectedNames, actual);
    }

    [Fact]
    public void TemplateHandlerAttribute_IsNotTheBaseOfTheDefaultAttributes()
    {
        // Assert
        Assert.Equal(typeof(UpdateHandlerAttribute), typeof(PollAttribute).BaseType);
        Assert.Equal(typeof(UpdateHandlerAttribute), typeof(ChatMemberAttribute).BaseType);
    }

    [Fact]
    public void TemplateHandlerAttribute_WithText_CarriesTheTemplate()
    {
        // Arrange
        (UpdateHandlerAttribute Attribute, string Text)[] attributes =
        [
            (new MessageCommandAttribute("/start"), "/start"),
            (new EditedMessageCommandAttribute("/edit"), "/edit"),
            (new ChannelPostCommandAttribute("/post"), "/post"),
            (new EditedChannelPostCommandAttribute("/post-edit"), "/post-edit"),
            (new CallbackQueryAttribute("menu:settings"), "menu:settings"),
            (new InlineQueryAttribute("gif {query}"), "gif {query}"),
            (new BusinessMessageAttribute("/inbox"), "/inbox"),
            (new EditedBusinessMessageAttribute("/inbox-edit"), "/inbox-edit"),
            (new GuestMessageAttribute("/guest"), "/guest")
        ];

        // Assert
        Assert.All(
            attributes,
            item =>
            {
                var template = Assert.IsType<TemplateHandlerAttribute>(item.Attribute, exactMatch: false);

                Assert.Equal(item.Text, template.Text);
            });
    }

    [Fact]
    public void TemplateHandlerAttribute_WithoutText_IsTheDefaultRoute()
    {
        // Act
        var attribute = new MessageCommandAttribute();

        // Assert
        Assert.Null(attribute.Text);
    }

    [Fact]
    public void TemplateHandlerAttribute_IgnoreCaseRoundTrips()
    {
        // Act
        var attribute = new MessageCommandAttribute("/start")
        {
            IgnoreCase = true
        };

        // Assert
        Assert.True(attribute.IgnoreCase);
    }
}
