using System.ComponentModel.DataAnnotations;

namespace Trivium.Sample.Postgres.Options;

/// <summary>Telegram settings for the sample bot, bound from the <c>Telegram</c> configuration section.</summary>
public sealed class SampleOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Telegram";

    /// <summary>The bot token.</summary>
    [Required(AllowEmptyStrings = false)]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global
    public string Token { get; set; } = string.Empty;

    /// <summary>The webhook secret Telegram sends in the secret header.</summary>
    [Required(AllowEmptyStrings = false)]
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global
    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>The bot username, without the leading <c>@</c>.</summary>
    // ReSharper disable once AutoPropertyCanBeMadeGetOnly.Global
    public string Username { get; set; } = "postgres_sample_bot";
}
