using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting.Configuration;

namespace Trivium.Hosting.Commands;

/// <summary>
/// Synchronizes the generated command catalog with Telegram once at startup. Runs after the identity service and before
/// the transports; a failure in one bot or scope is logged and does not stop the application.
/// </summary>
internal sealed partial class BotCommandSyncService(
    TriviumOptions options,
    Func<string, IReadOnlyList<BotCommand>> getCommands,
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
        var catalog = getCommands(bot.Name);

        foreach (var scope in bot.CommandSync.Scopes)
        {
            try
            {
                await SynchronizeScopeAsync(client, bot, catalog, scope, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                LogSyncFailed(logger, bot.Name, scope.Type, exception);
            }
        }
    }

    private async Task SynchronizeScopeAsync(
        ITelegramBotClient client,
        BotOptions bot,
        IReadOnlyList<BotCommand> catalog,
        BotCommandScope scope,
        CancellationToken ct)
    {
        if (bot.CommandSync.Mode is CommandSyncMode.MissingOnly && catalog.Count == 0)
        {
            return;
        }

        var current = await client.GetMyCommands(scope, cancellationToken: ct);
        var desired = bot.CommandSync.Mode is CommandSyncMode.Replace
            ? catalog
            : MergeMissing(current, catalog);

        if (AreEquivalent(current, desired))
        {
            LogAlreadySynchronized(logger, bot.Name, scope.Type);
            return;
        }

        if (desired.Count == 0)
        {
            await client.DeleteMyCommands(scope, cancellationToken: ct);
            LogDeleted(logger, bot.Name, scope.Type);
            return;
        }

        await client.SetMyCommands(desired, scope, cancellationToken: ct);
        LogSynchronized(logger, bot.Name, scope.Type, desired.Count);
    }

    private static List<BotCommand> MergeMissing(
        BotCommand[] current,
        IReadOnlyList<BotCommand> catalog)
    {
        var known = new HashSet<string>(
            current.Select(static command => command.Command),
            StringComparer.Ordinal);

        var missing = catalog.Where(command => known.Add(command.Command));

        return [.. current, .. missing];
    }

    private static bool AreEquivalent(BotCommand[] current, IReadOnlyList<BotCommand> desired)
    {
        if (current.Length != desired.Count)
        {
            return false;
        }

        return Enumerable
            .Range(0, current.Length)
            .All(index => string.Equals(current[index].Command, desired[index].Command, StringComparison.Ordinal) &&
                string.Equals(current[index].Description, desired[index].Description, StringComparison.Ordinal));
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "CommandsSynchronized",
        Level = LogLevel.Information,
        Message = "Synchronized {CommandCount} commands for bot {BotName} in scope {ScopeType}.")]
    private static partial void LogSynchronized(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType,
        int commandCount);

    [LoggerMessage(
        EventId = 2,
        EventName = "CommandsAlreadySynchronized",
        Level = LogLevel.Debug,
        Message = "Commands for bot {BotName} in scope {ScopeType} are already synchronized.")]
    private static partial void LogAlreadySynchronized(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType);

    [LoggerMessage(
        EventId = 3,
        EventName = "CommandsDeleted",
        Level = LogLevel.Information,
        Message = "Deleted commands for bot {BotName} in scope {ScopeType}.")]
    private static partial void LogDeleted(ILogger logger, string botName, BotCommandScopeType scopeType);

    [LoggerMessage(
        EventId = 4,
        EventName = "CommandSyncFailed",
        Level = LogLevel.Warning,
        Message = "Command sync failed for bot {BotName} in scope {ScopeType}; the bot keeps running.")]
    private static partial void LogSyncFailed(
        ILogger logger,
        string botName,
        BotCommandScopeType scopeType,
        Exception exception);
}
