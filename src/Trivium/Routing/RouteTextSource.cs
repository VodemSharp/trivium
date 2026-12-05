namespace Trivium.Routing;

/// <summary>Where a message route looks for its text.</summary>
public enum RouteTextSource
{
    /// <summary>The message text only. Telegram never treats a caption as a command, so this is the default.</summary>
    Text,

    /// <summary>The message caption only, for routes that react to media with a caption attached.</summary>
    Caption,

    /// <summary>The message text when the message has one, otherwise its caption.</summary>
    TextOrCaption
}
