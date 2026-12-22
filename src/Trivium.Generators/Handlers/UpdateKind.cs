namespace Trivium.Generators.Handlers;

/// <summary>
/// Mirrors <c>Trivium.Updates.UpdateKind</c>. The generator cannot reference the kernel, so the values are repeated
/// here and a test keeps the two in step.
/// </summary>
internal enum UpdateKind
{
    Unknown = 0,
    Message = 1,
    EditedMessage = 2,
    ChannelPost = 3,
    EditedChannelPost = 4,
    CallbackQuery = 5,
    InlineQuery = 6,
    ChosenInlineResult = 7,
    ShippingQuery = 8,
    PreCheckoutQuery = 9,
    Poll = 10,
    PollAnswer = 11,
    ChatMember = 12,
    MyChatMember = 13,
    ChatJoinRequest = 14,
    BusinessConnection = 15,
    BusinessMessage = 16,
    EditedBusinessMessage = 17,
    DeletedBusinessMessages = 18,
    MessageReaction = 19,
    MessageReactionCount = 20,
    ChatBoost = 21,
    RemovedChatBoost = 22,
    PurchasedPaidMedia = 23,
    GuestMessage = 24,
    ManagedBot = 25,
    Subscription = 26,
    StoppedMessageGeneration = 27,
    WidgetQuery = 28,
    SharedWidgetQuery = 29
}
