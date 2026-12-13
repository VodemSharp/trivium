namespace Trivium.Sample.Webhook;

/// <summary>Local defaults used when the Telegram settings are not configured.</summary>
public static class SampleDefaults
{
    /// <summary>The local bot token; replace it with a real token.</summary>
    public const string Token = "100:local-token";

    /// <summary>The local webhook secret.</summary>
    public const string Secret = "local-webhook-secret";

    /// <summary>The local bot username.</summary>
    public const string Username = "sample_bot";
}
