namespace Trivium.Sample.MultiBot.Options;

/// <summary>Telegram settings for the two multi-bot sample bots, bound from the <c>Telegram</c> section.</summary>
public sealed class SampleOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Telegram";

    /// <summary>The support bot registration.</summary>
    public SampleBotOptions SupportBot { get; init; } = new();

    /// <summary>The shop bot registration.</summary>
    public SampleBotOptions ShopBot { get; init; } = new();
}
