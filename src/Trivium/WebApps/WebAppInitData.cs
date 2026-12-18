using System.Collections.ObjectModel;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Identifiers;

namespace Trivium.WebApps;

/// <summary>The decoded fields of a validated Telegram Mini App <c>initData</c> payload.</summary>
public sealed class WebAppInitData
{
    /// <summary>Gets the user supplied by Telegram, or <see langword="null"/> when absent.</summary>
    public User? User { get; internal init; }

    /// <summary>Gets the user identifier supplied by Telegram, or <see langword="null"/> when absent.</summary>
    public UserId? UserId { get; internal init; }

    /// <summary>Gets the bot's chat partner supplied by Telegram, or <see langword="null"/> when absent.</summary>
    public User? Receiver { get; internal init; }

    /// <summary>Gets the chat where the Mini App was opened, or <see langword="null"/> when absent.</summary>
    public Chat? Chat { get; internal init; }

    /// <summary>Gets the chat type, or <see langword="null"/> when absent.</summary>
    public ChatType? ChatType { get; internal init; }

    /// <summary>Gets the unique chat instance identifier, or <see langword="null"/> when absent.</summary>
    public string? ChatInstance { get; internal init; }

    /// <summary>Gets the Mini App query identifier, or <see langword="null"/> when absent.</summary>
    public string? QueryId { get; internal init; }

    /// <summary>Gets the start parameter, or <see langword="null"/> when absent.</summary>
    public string? StartParam { get; internal init; }

    /// <summary>Gets the time in seconds after which a message can be sent, or <see langword="null"/> when absent.</summary>
    public long? CanSendAfter { get; internal init; }

    /// <summary>Gets the third-party signature, or <see langword="null"/> when absent.</summary>
    public string? Signature { get; internal init; }

    /// <summary>Gets the time at which Telegram signed the payload.</summary>
    public DateTimeOffset AuthDate { get; internal init; }

    /// <summary>Gets the decoded payload fields except <c>hash</c>.</summary>
    public IReadOnlyDictionary<string, string> Fields { get; internal init; } = new ReadOnlyDictionary<string, string>(
        new Dictionary<string, string>(StringComparer.Ordinal));

    internal WebAppInitData()
    {
    }
}
