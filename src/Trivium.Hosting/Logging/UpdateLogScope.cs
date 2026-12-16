using System.Globalization;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Hosting.Logging;

/// <summary>
/// Builds the structured scope that identifies the update a log entry belongs to. The keys are stable so providers and
/// tests can filter on them.
/// </summary>
internal static class UpdateLogScope
{
    internal const string BotIdKey = "BotId";
    internal const string BotNameKey = "BotName";
    internal const string UpdateIdKey = "UpdateId";
    internal const string UpdateKindKey = "UpdateKind";
    internal const string RouteKey = "Route";

    /// <summary>Creates the scope values for one dispatched update.</summary>
    /// <param name="context">The update context.</param>
    /// <returns>The ordered scope values.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is <see langword="null"/>.</exception>
    internal static IReadOnlyList<KeyValuePair<string, object?>> Create(TriviumContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var route = context.Match?.Route;

        return Create(
            context.Envelope.BotId.Value,
            context.BotInfo?.Name,
            context.Envelope.UpdateId.Value,
            context.Envelope.Kind,
            DescribeRoute(route));
    }

    /// <summary>Creates the scope values for one update when no context has been created yet.</summary>
    /// <param name="botId">The identifier of the bot that received the update.</param>
    /// <param name="botName">The name of the bot, or <see langword="null"/> when it is unknown.</param>
    /// <param name="updateId">The Telegram update identifier.</param>
    /// <param name="kind">The update kind.</param>
    /// <param name="route">The matched route name or identifier, or <see langword="null"/> when no route matched.</param>
    /// <returns>The ordered scope values.</returns>
    internal static IReadOnlyList<KeyValuePair<string, object?>> Create(
        long botId,
        string? botName,
        int updateId,
        UpdateKind kind,
        string? route)
    {
        return
        [
            new KeyValuePair<string, object?>(BotIdKey, botId),
            new KeyValuePair<string, object?>(BotNameKey, botName),
            new KeyValuePair<string, object?>(UpdateIdKey, updateId),
            new KeyValuePair<string, object?>(UpdateKindKey, kind.ToString()),
            new KeyValuePair<string, object?>(RouteKey, route)
        ];
    }

    private static string? DescribeRoute(Route? route)
    {
        if (route is null)
        {
            return null;
        }

        return route.Name ?? route.Id.Value.ToString(CultureInfo.InvariantCulture);
    }
}
