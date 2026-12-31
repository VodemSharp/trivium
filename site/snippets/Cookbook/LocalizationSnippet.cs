using Microsoft.Extensions.DependencyInjection;
using Trivium.Hosting.Commands;
using Trivium.Routing.Attributes;

namespace Trivium.Docs.Snippets.Cookbook;

[BotController]
[Bot("docs-localization")]
internal static class LocalizedCommandController
{
    [MessageCommand("/start")]
    [CommandDescription("Start the bot.")]
    [CommandDescription("Bot starten.", Language = "de")]
    [CommandOrder(1)]
    public static Task StartAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Ready.", ct);
    }

    [MessageCommand("/commands")]
    [CommandDescription("Show available commands.")]
    [CommandDescription("Verfügbare Befehle anzeigen.", Language = "de")]
    [CommandOrder(2)]
    public static Task ShowCommandsAsync(TriviumContext ctx, CancellationToken ct)
    {
        return ctx.ReplyAsync("Use /start.", ct);
    }
}

internal readonly record struct CommandDescriptionKey(string Command, string? Language);

internal sealed class ResourceCommandLocalizer : ICommandDescriptionLocalizer
{
    private static readonly Dictionary<CommandDescriptionKey, string> _descriptions = new()
    {
        [new CommandDescriptionKey("commands", "fr")] = "Afficher les commandes disponibles."
    };

    public ValueTask<string?> ResolveDescriptionAsync(string command, string? languageCode, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var key = new CommandDescriptionKey(command, languageCode);
        var found = _descriptions.TryGetValue(key, out var description);

        return ValueTask.FromResult(found ? description : null);
    }
}

internal static class LocalizationRegistration
{
    public static void Register(IServiceCollection services)
    {
        services.AddSingleton<ICommandDescriptionLocalizer, ResourceCommandLocalizer>();
    }
}
