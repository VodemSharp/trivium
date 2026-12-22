namespace Trivium.Updates;

/// <summary>
/// The kind of a Telegram update. Mirrors every <c>Telegram.Bot.Types.Enums.UpdateType</c> value.
/// </summary>
// Mirrored by Trivium.Generators/Handlers/UpdateKind.cs and UpdateKindExtensions (values, names and Telegram payload
// types); MetadataTests keeps them in step.
public enum UpdateKind
{
    /// <summary>An update kind this Trivium version does not recognize.</summary>
    Unknown = 0,

    /// <summary>A new message.</summary>
    Message,

    /// <summary>An edited message.</summary>
    EditedMessage,

    /// <summary>A new channel post.</summary>
    ChannelPost,

    /// <summary>An edited channel post.</summary>
    EditedChannelPost,

    /// <summary>A callback query from an inline keyboard button.</summary>
    CallbackQuery,

    /// <summary>An inline query.</summary>
    InlineQuery,

    /// <summary>The result of an inline query chosen by the user.</summary>
    ChosenInlineResult,

    /// <summary>A shipping query.</summary>
    ShippingQuery,

    /// <summary>A pre-checkout query.</summary>
    PreCheckoutQuery,

    /// <summary>A poll state update.</summary>
    Poll,

    /// <summary>An answer to a poll.</summary>
    PollAnswer,

    /// <summary>A chat member's status changed.</summary>
    ChatMember,

    /// <summary>The bot's own chat member status changed.</summary>
    MyChatMember,

    /// <summary>A request to join a chat.</summary>
    ChatJoinRequest,

    /// <summary>A business connection was enabled or disabled.</summary>
    BusinessConnection,

    /// <summary>A message in a business account.</summary>
    BusinessMessage,

    /// <summary>An edited message in a business account.</summary>
    EditedBusinessMessage,

    /// <summary>Messages deleted from a business account.</summary>
    DeletedBusinessMessages,

    /// <summary>A message reaction changed.</summary>
    MessageReaction,

    /// <summary>Aggregate message reaction counts changed.</summary>
    MessageReactionCount,

    /// <summary>A chat received a boost.</summary>
    ChatBoost,

    /// <summary>A chat boost was removed.</summary>
    RemovedChatBoost,

    /// <summary>Paid media was purchased.</summary>
    PurchasedPaidMedia,

    /// <summary>A message sent by a guest bot.</summary>
    GuestMessage,

    /// <summary>A managed bot was created or changed.</summary>
    ManagedBot,

    /// <summary>A user's payment subscription changed.</summary>
    Subscription,

    /// <summary>A user asked the bot to stop generating a message.</summary>
    StoppedMessageGeneration,

    /// <summary>A query sent by an HTML widget in a message.</summary>
    WidgetQuery,

    /// <summary>A query sent by a forwarded shared HTML widget.</summary>
    SharedWidgetQuery
}
