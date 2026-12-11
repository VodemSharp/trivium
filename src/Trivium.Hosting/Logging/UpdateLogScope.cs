using System.Globalization;
using Trivium.Routing;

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

        return
        [
            new KeyValuePair<string, object?>(BotIdKey, context.Envelope.BotId.Value),
            new KeyValuePair<string, object?>(BotNameKey, context.BotInfo?.Name),
            new KeyValuePair<string, object?>(UpdateIdKey, context.Envelope.UpdateId.Value),
            new KeyValuePair<string, object?>(UpdateKindKey, context.Envelope.Kind.ToString()),
            new KeyValuePair<string, object?>(RouteKey, DescribeRoute(route))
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
