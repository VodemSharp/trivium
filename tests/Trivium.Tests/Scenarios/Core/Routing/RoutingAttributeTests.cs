using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types.Enums;
using Trivium.Routing.Attributes;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class RoutingAttributeTests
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

    [Fact]
    public void ControllerLifetimeAttribute_CarriesTheLifetime()
    {
        // Act
        var attribute = new ControllerLifetimeAttribute(ServiceLifetime.Singleton);

        // Assert
        Assert.Equal(ServiceLifetime.Singleton, attribute.Lifetime);
    }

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
            typeof(MessageCommandAttribute),
            typeof(EditedMessageCommandAttribute),
            typeof(BusinessMessageAttribute),
            typeof(EditedBusinessMessageAttribute),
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

    [Fact]
    public void UpdateHandlerAttribute_WithoutAKind_IsTheCatchAll()
    {
        // Act
        var attribute = new UpdateHandlerAttribute();

        // Assert
        Assert.Null(attribute.Kind);
    }

    [Fact]
    public void UpdateHandlerAttribute_WithAKind_TargetsThatKind()
    {
        // Act
        var attribute = new UpdateHandlerAttribute(UpdateKind.Poll);

        // Assert
        Assert.Equal(UpdateKind.Poll, attribute.Kind);
    }

    [Fact]
    public void ConvenienceAttributes_ForwardTheirUpdateKind()
    {
        // Arrange
        UpdateHandlerAttribute[] attributes =
        [
            new MessageCommandAttribute(),
            new EditedMessageCommandAttribute(),
            new ChannelPostCommandAttribute(),
            new EditedChannelPostCommandAttribute(),
            new CallbackQueryAttribute(),
            new InlineQueryAttribute(),
            new ChosenInlineResultAttribute(),
            new ShippingQueryAttribute(),
            new PreCheckoutQueryAttribute(),
            new PollAttribute(),
            new PollAnswerAttribute(),
            new ChatMemberAttribute(),
            new MyChatMemberAttribute(),
            new ChatJoinRequestAttribute(),
            new BusinessConnectionAttribute(),
            new BusinessMessageAttribute(),
            new EditedBusinessMessageAttribute(),
            new DeletedBusinessMessagesAttribute(),
            new MessageReactionAttribute(),
            new MessageReactionCountAttribute(),
            new ChatBoostAttribute(),
            new RemovedChatBoostAttribute(),
            new PurchasedPaidMediaAttribute(),
            new GuestMessageAttribute(),
            new ManagedBotAttribute(),
            new SubscriptionAttribute(),
            new StoppedMessageGenerationAttribute()
        ];

        UpdateKind[] expected =
        [
            UpdateKind.Message,
            UpdateKind.EditedMessage,
            UpdateKind.ChannelPost,
            UpdateKind.EditedChannelPost,
            UpdateKind.CallbackQuery,
            UpdateKind.InlineQuery,
            UpdateKind.ChosenInlineResult,
            UpdateKind.ShippingQuery,
            UpdateKind.PreCheckoutQuery,
            UpdateKind.Poll,
            UpdateKind.PollAnswer,
            UpdateKind.ChatMember,
            UpdateKind.MyChatMember,
            UpdateKind.ChatJoinRequest,
            UpdateKind.BusinessConnection,
            UpdateKind.BusinessMessage,
            UpdateKind.EditedBusinessMessage,
            UpdateKind.DeletedBusinessMessages,
            UpdateKind.MessageReaction,
            UpdateKind.MessageReactionCount,
            UpdateKind.ChatBoost,
            UpdateKind.RemovedChatBoost,
            UpdateKind.PurchasedPaidMedia,
            UpdateKind.GuestMessage,
            UpdateKind.ManagedBot,
            UpdateKind.Subscription,
            UpdateKind.StoppedMessageGeneration
        ];

        // Act
        var actual = attributes
            .Select(static attribute => attribute.Kind
                ?? throw new InvalidOperationException("A convenience attribute must declare a kind."))
            .ToArray();

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ConvenienceAttributes_AreTheDocumentedSet()
    {
        // Arrange
        string[] expected =
        [
            "BusinessConnectionAttribute",
            "BusinessMessageAttribute",
            "CallbackQueryAttribute",
            "ChannelPostCommandAttribute",
            "ChatBoostAttribute",
            "ChatJoinRequestAttribute",
            "ChatMemberAttribute",
            "ChosenInlineResultAttribute",
            "DeletedBusinessMessagesAttribute",
            "EditedBusinessMessageAttribute",
            "EditedChannelPostCommandAttribute",
            "EditedMessageCommandAttribute",
            "GuestMessageAttribute",
            "InlineQueryAttribute",
            "ManagedBotAttribute",
            "MessageCommandAttribute",
            "MessageReactionAttribute",
            "MessageReactionCountAttribute",
            "MyChatMemberAttribute",
            "PollAnswerAttribute",
            "PollAttribute",
            "PreCheckoutQueryAttribute",
            "PurchasedPaidMediaAttribute",
            "RemovedChatBoostAttribute",
            "ShippingQueryAttribute",
            "StoppedMessageGenerationAttribute",
            "SubscriptionAttribute"
        ];

        // Act
        var actual = typeof(UpdateHandlerAttribute).Assembly
            .GetTypes()
            .Where(static type => type.IsSubclassOf(typeof(UpdateHandlerAttribute)) && !type.IsAbstract)
            .Select(static type => type.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        // Assert
        Assert.Equal(expected, actual);
    }
}
