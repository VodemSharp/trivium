using System.Threading.Channels;
using Telegram.Bot.Types;
using Trivium.Identifiers;

namespace Trivium.AspNetCore.Webhooks;

/// <summary>A bounded queue of webhook updates for one bot.</summary>
internal sealed class WebhookDispatchQueue
{
    private readonly Channel<WebhookQueuedUpdate> _channel;

    internal WebhookDispatchQueue(int capacity)
    {
        _channel = Channel.CreateBounded<WebhookQueuedUpdate>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });
    }

    internal bool TryEnqueue(BotId botId, Update update)
    {
        ArgumentNullException.ThrowIfNull(update);

        return _channel.Writer.TryWrite(new WebhookQueuedUpdate(botId, update));
    }

    internal IAsyncEnumerable<WebhookQueuedUpdate> ReadAllAsync(CancellationToken ct)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }

    internal void Complete()
    {
        _channel.Writer.TryComplete();
    }
}
