namespace Trivium.Hosting.Configuration;

/// <summary>The transport a bot uses to receive updates.</summary>
public enum BotTransport
{
    /// <summary>The bot is configured but explicitly disabled.</summary>
    None,

    /// <summary>The bot receives updates through long polling.</summary>
    Polling,

    /// <summary>The bot receives updates through the webhook endpoint.</summary>
    Webhook
}
