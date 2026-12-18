namespace Trivium.Sample.MultiBot.Options;

/// <summary>The token and username of one sample bot.</summary>
public sealed class SampleBotOptions
{
    /// <summary>The bot token.</summary>
    public string Token { get; init; } = string.Empty;

    /// <summary>The bot username, without the leading <c>@</c>.</summary>
    public string Username { get; init; } = string.Empty;
}
