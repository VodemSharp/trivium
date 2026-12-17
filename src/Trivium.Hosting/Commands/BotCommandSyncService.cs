using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting.Configuration;
using Trivium.Routing;

namespace Trivium.Hosting.Commands;

/// <summary>
/// Synchronizes the generated command manifest with Telegram once at startup. Runs after the identity service and before
/// the transports; a failure in one bot, scope or language is logged and does not stop the application. The manifest is
/// grouped by scope and language; an optional <see cref="ICommandDescriptionLocalizer"/> resolves descriptions with a
/// fallback to the entry's declared description.
/// </summary>
internal sealed partial class BotCommandSyncService(
    TriviumOptions options,
    Func<string, IReadOnlyList<CommandManifestEntry>> getManifest,
    IServiceProvider provider,
    ILogger<BotCommandSyncService> logger) : IHostedService
{
    /// <inheritdoc />
    public async Task StartAsync(CancellationToken ct)
    {
        foreach (var bot in options.Bots)
        {
            if (bot.CommandSync.Mode is CommandSyncMode.None ||
                bot.Transport is BotTransport.None ||
                bot.BotId is null)
            {
                continue;
            }

            await SynchronizeBotAsync(bot, ct);
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    private async Task SynchronizeBotAsync(BotOptions bot, CancellationToken ct)
    {
        var client = provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name);
        var localizer = provider.GetService<ICommandDescriptionLocalizer>();
        var manifest = getManifest(bot.Name);

        foreach (var scope in bot.CommandSync.Scopes)
        {
            var entries = SelectEntries(manifest, scope);
            var languages = CollectLanguages(bot.CommandSync.Languages, entries);

            foreach (var language in languages)
            {
                try
                {
                    await SynchronizeScopeAsync(client, bot, entries, scope, language, localizer, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    var languageName = FormatLanguage(language);

                    LogSyncFailed(logger, bot.Name, scope.Type, languageName, exception);
                }
            }
        }
    }

    private async Task SynchronizeScopeAsync(
        ITelegramBotClient client,
        BotOptions bot,
        IReadOnlyList<CommandManifestEntry> entries,
        BotCommandScope scope,
        string language,
        ICommandDescriptionLocalizer? localizer,
        CancellationToken ct)
    {
        var desired = await BuildCommandsAsync(entries, language, localizer, ct);

        if (bot.CommandSync.Mode is CommandSyncMode.MissingOnly && desired.Count == 0)
        {
            return;
        }

        var languageCode = string.IsNullOrEmpty(language) ? null : language;
        var languageName = FormatLanguage(language);
        var current = await client.GetMyCommands(scope, languageCode, cancellationToken: ct);
        var desiredCommands = bot.CommandSync.Mode is CommandSyncMode.Replace
            ? desired
            : MergeMissing(current, desired);

        if (AreEquivalent(current, desiredCommands))
        {
            LogAlreadySynchronized(logger, bot.Name, scope.Type, languageName);
            return;
        }

        if (desiredCommands.Count == 0)
        {
            await client.DeleteMyCommands(scope, languageCode, cancellationToken: ct);
            LogDeleted(logger, bot.Name, scope.Type, languageName);
            return;
        }

        await client.SetMyCommands(desiredCommands, scope, languageCode, cancellationToken: ct);
        LogSynchronized(logger, bot.Name, scope.Type, languageName, desiredCommands.Count);
    }

    private static List<CommandManifestEntry> SelectEntries(
        IReadOnlyList<CommandManifestEntry> manifest,
        BotCommandScope scope)
    {
        return [.. manifest.Where(entry => !entry.Hidden && AppliesToScope(entry.Scope, scope))];
    }

    private static bool AppliesToScope(BotCommandScopeType? entryScope, BotCommandScope scope)
    {
        return entryScope is null || entryScope == scope.Type;
    }

    private static string[] CollectLanguages(
        IReadOnlyList<string> configured,
        IReadOnlyList<CommandManifestEntry> entries)
    {
        var languages = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        AddLanguage(languages, seen, string.Empty);

        foreach (var language in configured)
        {
            AddLanguage(languages, seen, language);
        }

        foreach (var entry in entries)
        {
            if (entry.Language is { } language)
            {
                AddLanguage(languages, seen, language);
            }
        }

        return [.. languages];
    }

    private static void AddLanguage(List<string> languages, HashSet<string> seen, string language)
    {
        if (seen.Add(language))
        {
            languages.Add(language);
        }
    }

    private static async Task<List<BotCommand>> BuildCommandsAsync(
        IReadOnlyList<CommandManifestEntry> entries,
        string language,
        ICommandDescriptionLocalizer? localizer,
        CancellationToken ct)
    {
        var commands = new List<BotCommand>();
        var grouped = new List<List<CommandManifestEntry>>();
        var indexes = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var entry in entries)
        {
            if (entry.Hidden)
            {
                continue;
            }

            if (!indexes.TryGetValue(entry.Command, out var index))
            {
                index = grouped.Count;
                indexes.Add(entry.Command, index);
                grouped.Add([entry]);
            }
            else
            {
                grouped[index].Add(entry);
            }
        }

        var languageCode = string.IsNullOrEmpty(language) ? null : language;

        foreach (var group in grouped)
        {
            var selected = SelectEntry(group, language);

            if (selected is null)
            {
                continue;
            }

            var description = selected.Description;

            if (localizer is not null)
            {
                var localized = await localizer.ResolveDescriptionAsync(selected.Command, languageCode, ct);

                if (!string.IsNullOrWhiteSpace(localized))
                {
                    description = localized;
                }
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                continue;
            }

            var command = new BotCommand(selected.Command, description);

            if (selected.Ephemeral)
            {
                command.IsEphemeral = true;
            }

            commands.Add(command);
        }

        return commands;
    }

    private static CommandManifestEntry? SelectEntry(
        IReadOnlyList<CommandManifestEntry> entries,
        string language)
    {
        if (language.Length == 0)
        {
            return SelectForLanguage(entries, language: null);
        }

        var translation = SelectForLanguage(entries, language);

        return translation ?? SelectForLanguage(entries, language: null);
    }

    private static CommandManifestEntry? SelectForLanguage(
        IReadOnlyList<CommandManifestEntry> entries,
        string? language)
    {
        CommandManifestEntry? fallback = null;

        foreach (var entry in entries)
        {
            var matches = language is null
                ? entry.Language is null
                : string.Equals(entry.Language, language, StringComparison.Ordinal);

            if (!matches)
            {
                continue;
            }

            if (entry.Scope is not null)
            {
                return entry;
            }

            fallback ??= entry;
        }

        return fallback;
    }

    private static string FormatLanguage(string language)
    {
        return string.IsNullOrEmpty(language) ? "default" : language;
    }

    private static List<BotCommand> MergeMissing(
        BotCommand[] current,
        IReadOnlyList<BotCommand> manifest)
    {
        var known = new HashSet<string>(
            current.Select(static command => command.Command),
            StringComparer.Ordinal);

        var missing = manifest.Where(command => known.Add(command.Command));

        return [.. current, .. missing];
    }

    private static bool AreEquivalent(BotCommand[] current, List<BotCommand> desired)
    {
        if (current.Length != desired.Count)
        {
            return false;
        }

        return Enumerable
            .Range(0, current.Length)
            .All(index => string.Equals(current[index].Command, desired[index].Command, StringComparison.Ordinal) &&
                string.Equals(current[index].Description, desired[index].Description, StringComparison.Ordinal) &&
                current[index].IsEphemeral == desired[index].IsEphemeral);
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "CommandsSynchronized",
        Level = LogLevel.Information,
        Message = "Synchronized {CommandCount} commands for bot {BotName} in scope {ScopeType} for language {Language}.")]
    private static partial void LogSynchronized(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType,
        string language,
        int commandCount);

    [LoggerMessage(
        EventId = 2,
        EventName = "CommandsAlreadySynchronized",
        Level = LogLevel.Debug,
        Message = "Commands for bot {BotName} in scope {ScopeType} for language {Language} are already synchronized.")]
    private static partial void LogAlreadySynchronized(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType,
        string language);

    [LoggerMessage(
        EventId = 3,
        EventName = "CommandsDeleted",
        Level = LogLevel.Information,
        Message = "Deleted commands for bot {BotName} in scope {ScopeType} for language {Language}.")]
    private static partial void LogDeleted(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType,
        string language);

    [LoggerMessage(
        EventId = 4,
        EventName = "CommandSyncFailed",
        Level = LogLevel.Warning,
        Message = "Command sync failed for bot {BotName} in scope {ScopeType} for language {Language}; the bot keeps running.")]
    private static partial void LogSyncFailed(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType,
        string language,
        Exception exception);
}
