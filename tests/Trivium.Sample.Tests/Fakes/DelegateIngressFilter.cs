using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;

namespace Trivium.Sample.Tests.Fakes;

internal sealed class DelegateIngressFilter(Func<BotId, Update, CancellationToken, IngressOutcome> filter)
    : IUpdateIngressFilter
{
    public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
    {
        return new ValueTask<IngressOutcome>(filter(botId, update, ct));
    }
}
