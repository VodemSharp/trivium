using System.Diagnostics.CodeAnalysis;
using Trivium.Hosting.Configuration;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

internal static class LocalizationExamples
{
    internal static void ConfigureSync(TriviumBuilder trivium, string token)
    {
        #region sync-setup
        trivium.AddBot("docs-localization", bot => bot
            .UsePolling()
            .WithToken(token)
            .WithUsername("my_bot")
            .WithCommandSync(CommandSyncMode.MissingOnly)
            .WithCommandLanguages("fr"));
        #endregion sync-setup
    }
}

[BotController]
[Bot("docs-localization-messages")]
internal static class LocalizedMessageController
{
    [SuppressMessage("Roslynator", "RCS1118", Justification = "Snippet shows a runtime language lookup.")]
    [SuppressMessage(
        "ReSharper",
        "ConvertToConstant.Local",
        Justification = "Snippet shows a runtime language lookup.")]
    #region message-handler
    [MessageCommand("/start")]
    [CommandDescription("Start the bot.")]
    [CommandDescription("Bot starten.", Language = "de")]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        var language = "de"; // Resolve from your user profile or Telegram's language_code.
        var text = language == "de" ? "Bot ist bereit." : "Bot is ready.";

        return ctx.ReplyAsync(text, ct);
    }
    #endregion message-handler
}
