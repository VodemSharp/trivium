namespace Trivium.Hosting.Configuration;

/// <summary>Configures one bot inside <see cref="TriviumBuilder.AddBot"/>.</summary>
public sealed class BotBuilder
{
    /// <summary>Gets the chosen transport, or <see langword="null"/> when none was chosen yet.</summary>
    internal BotTransport? Transport { get; private set; }

    /// <summary>Configures the bot to receive updates through long polling.</summary>
    /// <returns>This builder.</returns>
    public BotBuilder UsePolling()
    {
        Transport = BotTransport.Polling;

        return this;
    }

    /// <summary>Configures the bot to receive updates through the webhook endpoint.</summary>
    /// <returns>This builder.</returns>
    public BotBuilder UseWebhook()
    {
        Transport = BotTransport.Webhook;

        return this;
    }

    /// <summary>Explicitly disables the bot without removing its configuration.</summary>
    /// <returns>This builder.</returns>
    public BotBuilder UseNone()
    {
        Transport = BotTransport.None;

        return this;
    }
}
