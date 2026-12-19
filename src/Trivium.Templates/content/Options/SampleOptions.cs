using System.ComponentModel.DataAnnotations;

namespace Trivium.Bot.Template.Options;

/// <summary>Telegram settings for the bot, bound from the <c>Telegram</c> configuration section.</summary>
public sealed class SampleOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Telegram";

    /// <summary>The bot token.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Token { get; init; } = string.Empty;

#if (UseWebhook)
    /// <summary>The webhook secret Telegram sends in the secret header.</summary>
    [Required(AllowEmptyStrings = false)]
    public string WebhookSecret { get; init; } = string.Empty;
#endif

    /// <summary>The bot username, without the leading <c>@</c>.</summary>
    public string Username { get; init; } = "sample_bot";
}
