using Telegram.Bot.Types;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Dispatch;

/// <summary>The default ingress pipeline: filters run in registration order and the first stop wins.</summary>
public sealed class UpdateIngress : IUpdateIngress
{
    private readonly IUpdateIngressFilter[] _filters;

    /// <summary>Initializes the pipeline with the filters in run order.</summary>
    /// <param name="filters">The filters, run in the given order.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filters"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">Thrown when a filter is <see langword="null"/>.</exception>
    public UpdateIngress(IReadOnlyList<IUpdateIngressFilter> filters)
    {
        ArgumentNullException.ThrowIfNull(filters);

        if (filters.Contains(null!))
        {
            throw new TriviumConfigurationException("An ingress filter cannot be null.");
        }

        _filters = [.. filters];
    }

    /// <summary>Gets the pipeline that runs no filters and continues every update.</summary>
    public static UpdateIngress Empty { get; } = new([]);

    /// <inheritdoc />
    public async ValueTask<IngressOutcome> RunAsync(BotId botId, Update update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        foreach (var filter in _filters)
        {
            var outcome = await filter.FilterAsync(botId, update, ct);

            if (outcome != IngressOutcome.Continue)
            {
                return outcome;
            }
        }

        return IngressOutcome.Continue;
    }

    /// <inheritdoc />
    public async ValueTask CompleteAsync(BotId botId, Update update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        foreach (var filter in _filters)
        {
            await filter.CompleteAsync(botId, update, ct);
        }
    }

    /// <inheritdoc />
    public async ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        foreach (var filter in _filters)
        {
            await filter.AbandonAsync(botId, update, ct);
        }
    }
}
