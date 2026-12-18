namespace Trivium.Sample.Polling.Options;

/// <summary>Telegram settings for the polling sample bot, bound from the <c>Telegram</c> configuration section.</summary>
public sealed class SampleOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Telegram";

    /// <summary>The bot token.</summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>The bot username, without the leading <c>@</c>.</summary>
    public string Username { get; init; } = "polling_sample_bot";

    /// <summary>The Telegram user identifier allowed to run the guarded admin commands.</summary>
    public long OwnerUserId { get; init; } = 1;
}
