using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.Hosting.Bots;

/// <summary>
/// Resolves the canonical username of every enabled bot that did not configure one explicitly, so
/// <c>/command@username</c> normalization works without hand-written configuration. Runs before the transports start and
/// materializes the dispatchers afterwards so they capture the resolved names.
/// </summary>
internal sealed partial class BotIdentityService(
    IBotRegistry registry,
    IServiceProvider provider,
    ILogger<BotIdentityService> logger) : IHostedService
{
    /// <inheritdoc />
    public async Task StartAsync(CancellationToken ct)
    {
        foreach (var bot in registry.Bots)
        {
            if (bot.Transport is BotTransport.None || bot.BotId is null)
            {
                continue;
            }

            if (bot.Username is not null)
            {
                LogConfiguredUsername(logger, bot.Name);
                continue;
            }

            var client = provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name);
            BotFullInfo? me;

            try
            {
                me = await client.GetMe(ct);
            }
            catch (ApiRequestException exception)
            {
                throw new TriviumConfigurationException(
                    $"Bot '{bot.Name}' could not resolve its identity: {exception.Message}",
                    exception);
            }

            if (me is null)
            {
                throw new TriviumConfigurationException(
                    $"Bot '{bot.Name}' did not report a username; configure it with WithUsername(...).");
            }

            var username = me.Username;

            if (string.IsNullOrWhiteSpace(username))
            {
                throw new TriviumConfigurationException(
                    $"Bot '{bot.Name}' did not report a username; configure it with WithUsername(...).");
            }

            bot.Username = username;

            LogResolvedUsername(logger, bot.Name, username);
        }

        MaterializeDispatchers();
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    private void MaterializeDispatchers()
    {
        foreach (var bot in registry.Bots)
        {
            if (bot.Transport is BotTransport.None || bot.BotId is null)
            {
                continue;
            }

            _ = provider.GetRequiredKeyedService<IUpdateDispatcher>(bot.Name);
        }
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "ConfiguredBotUsername",
        Level = LogLevel.Debug,
        Message = "Bot {BotName} has a configured username.")]
    private static partial void LogConfiguredUsername(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 2,
        EventName = "ResolvedBotUsername",
        Level = LogLevel.Information,
        Message = "Resolved username {Username} for bot {BotName}.")]
    private static partial void LogResolvedUsername(ILogger logger, string botName, string username);
}
