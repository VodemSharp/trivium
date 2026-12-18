using System.ComponentModel.DataAnnotations;

namespace Trivium.Sample.Business.Options;

/// <summary>Telegram settings for the business sample bot, bound from the <c>Telegram</c> configuration section.</summary>
public sealed class SampleOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Telegram";

    /// <summary>The bot token.</summary>
    [Required(AllowEmptyStrings = false)]
    public string Token { get; init; } = string.Empty;

    /// <summary>The webhook secret Telegram sends in the secret header.</summary>
    [Required(AllowEmptyStrings = false)]
    public string WebhookSecret { get; init; } = string.Empty;

    /// <summary>The bot username, without the leading <c>@</c>.</summary>
    public string Username { get; init; } = "business_sample_bot";
}
