namespace Trivium.Sample.Checkout.Options;

/// <summary>Telegram settings for the checkout sample, bound from <c>Telegram</c>.</summary>
public sealed class SampleOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Telegram";

    /// <summary>The bot token.</summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>Whether Bot API calls use Telegram's test environment.</summary>
    public bool UseTestEnvironment { get; init; }
}
