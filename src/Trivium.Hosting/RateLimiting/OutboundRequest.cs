using System.Globalization;
using Trivium.Identifiers;

namespace Trivium.Hosting.RateLimiting;

/// <summary>Describes one outbound Telegram Bot API request passed to an outbound rate limiter.</summary>
public sealed class OutboundRequest
{
    /// <summary>Gets the bot sending the request.</summary>
    public BotId BotId { get; }

    /// <summary>Gets the Bot API method name, such as <c>sendMessage</c>.</summary>
    public string MethodName { get; }

    /// <summary>Gets the numeric target chat identifier, or <see langword="null"/> when the request has no chat target
    /// or targets a chat by username.</summary>
    public ChatId? ChatId { get; }

    /// <summary>Gets the target chat username without the leading <c>@</c>, or <see langword="null"/> when absent.</summary>
    public string? ChatUsername { get; }

    /// <summary>Gets whether the request targets a chat.</summary>
    public bool HasChat => ChatId.HasValue || ChatUsername is not null;

    /// <summary>
    /// Gets whether the target is a group, supergroup or channel. Numeric identifiers of private chats are positive;
    /// group, supergroup and channel identifiers are negative, and username targets are treated conservatively as
    /// group targets.
    /// </summary>
    public bool IsGroup => ChatId is { Value: < 0 } || ChatUsername is not null;

    /// <summary>Gets a stable key for the targeted chat, or <see langword="null"/> when the request is bot-level.</summary>
    public string? ChatKey
    {
        get
        {
            if (ChatId is { } chatId)
            {
                return chatId.Value.ToString(CultureInfo.InvariantCulture);
            }

            return ChatUsername is null
                ? null
                : string.Create(CultureInfo.InvariantCulture, $"@{ChatUsername}");
        }
    }

    /// <summary>Initializes an outbound request description.</summary>
    /// <param name="botId">The bot sending the request.</param>
    /// <param name="methodName">The Bot API method name.</param>
    /// <param name="chatId">The numeric target chat identifier, or <see langword="null"/>.</param>
    /// <param name="chatUsername">The target chat username, with or without a leading <c>@</c>, or <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="methodName"/> is empty or when both <paramref name="chatId"/> and
    /// <paramref name="chatUsername"/> are supplied.
    /// </exception>
    public OutboundRequest(
        BotId botId,
        string methodName,
        ChatId? chatId = null,
        string? chatUsername = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(methodName);

        if (chatUsername is not null)
        {
            chatUsername = chatUsername.Trim();

            if (chatUsername.StartsWith('@'))
            {
                chatUsername = chatUsername[1..];
            }

            if (chatUsername.Length == 0)
            {
                chatUsername = null;
            }
        }

        if (chatId.HasValue && chatUsername is not null)
        {
            throw new ArgumentException(
                "Specify either a numeric chat id or a chat username, not both.",
                nameof(chatUsername));
        }

        BotId = botId;
        MethodName = methodName;
        ChatId = chatId;
        ChatUsername = chatUsername;
    }
}
