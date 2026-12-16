using System.Reflection;
using Trivium.Routing.Attributes;
using Trivium.Updates;

namespace Trivium.Tests.Routing.Attributes;

public sealed class UpdateHandlerAttributeTests
{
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
    public void MessageCommandAttribute_MetadataRoundTrips()
    {
        // Act
        var attribute = new MessageCommandAttribute("/vote")
        {
            Description = "Record the vote",
            Order = 2,
            Hidden = true
        };

        // Assert
        Assert.Equal("/vote", attribute.Text);
        Assert.Equal("Record the vote", attribute.Description);
        Assert.Equal(2, attribute.Order);
        Assert.True(attribute.Hidden);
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
