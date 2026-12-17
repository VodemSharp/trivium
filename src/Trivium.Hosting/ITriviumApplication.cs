using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Routing;

namespace Trivium.Hosting;

/// <summary>
/// The generated entry point the host uses to compose an application. The source generator emits one
/// <c>Trivium.Generated.TriviumApplication</c> implementing this contract; <c>AddTrivium</c> consumes it through a
/// generic constraint, so no reflection or assembly scanning is involved.
/// </summary>
public interface ITriviumApplication
{
    /// <summary>Builds the immutable route table from the declared routes.</summary>
    /// <returns>The route table.</returns>
    static abstract TriviumRouteTable CreateRouteTable();

    /// <summary>Creates the generated direct-call invoker.</summary>
    /// <returns>The invoker.</returns>
    static abstract IHandlerInvoker CreateHandlerInvoker();

    /// <summary>Registers the generated DI services, including instance controllers.</summary>
    /// <param name="services">The service collection to register into.</param>
    static abstract void RegisterServices(IServiceCollection services);

    /// <summary>Gets the commands advertised for one bot.</summary>
    /// <param name="botName">The bot name.</param>
    /// <returns>The commands for that bot, in manifest order.</returns>
    static abstract IReadOnlyList<BotCommand> GetCommands(string botName);

    /// <summary>
    /// Gets the full command manifest for one bot, including scope, language, hidden and ephemeral metadata.
    /// </summary>
    /// <param name="botName">The bot name.</param>
    /// <returns>The manifest entries for that bot, in manifest order.</returns>
    static abstract IReadOnlyList<CommandManifestEntry> GetCommandManifest(string botName);

    /// <summary>Gets the minimal allowed-update set for one bot.</summary>
    /// <param name="botName">The bot name.</param>
    /// <returns>The update types that bot routes serve.</returns>
    static abstract IReadOnlyList<UpdateType> GetAllowedUpdates(string botName);
}
