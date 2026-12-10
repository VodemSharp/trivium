using System.Globalization;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Dispatch;

/// <summary>
/// The dictionary-based invoker: each route identifier maps to a strongly typed delegate. It backs the M1 pipeline and
/// tests; the generator emits direct call sites behind the same interface.
/// </summary>
public sealed class DictionaryHandlerInvoker : IHandlerInvoker
{
    private readonly Dictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>> _handlers;

    /// <summary>Initializes the invoker with one delegate per route.</summary>
    /// <param name="handlers">The delegates, keyed by the route they serve.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="handlers"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">Thrown when a handler is <see langword="null"/>.</exception>
    public DictionaryHandlerInvoker(
        IReadOnlyDictionary<RouteId, Func<TriviumContext, CancellationToken, ValueTask>> handlers)
    {
        ArgumentNullException.ThrowIfNull(handlers);

        foreach (var pair in handlers)
        {
            if (pair.Value is null)
            {
                throw new TriviumConfigurationException(
                    string.Create(CultureInfo.InvariantCulture, $"Route {pair.Key.Value} has a null handler."));
            }
        }

        _handlers = handlers.ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    /// <inheritdoc />
    public bool CanInvoke(RouteId routeId)
    {
        return _handlers.ContainsKey(routeId);
    }

    /// <inheritdoc />
    /// <exception cref="TriviumInvocationException">The route has no handler.</exception>
    public ValueTask InvokeAsync(RouteId routeId, TriviumContext ctx, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        if (!_handlers.TryGetValue(routeId, out var handler))
        {
            throw new TriviumInvocationException(
                string.Create(CultureInfo.InvariantCulture, $"Route {routeId.Value} has no handler."));
        }

        return handler(ctx, ct);
    }
}
