using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Telegram.Bot.Types;
using Trivium.Identifiers;
using Trivium.Telemetry;

namespace Trivium.AspNetCore.Webhooks;

/// <summary>A bounded queue of webhook updates for one bot.</summary>
internal sealed class WebhookDispatchQueue
{
    private readonly Channel<WebhookQueuedUpdate> _channel;
    private readonly string _botName;

    internal WebhookDispatchQueue(int capacity, string botName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(botName);

        _botName = botName;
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

        var parent = Activity.Current?.Context ?? default;

        if (!_channel.Writer.TryWrite(new WebhookQueuedUpdate(botId, update, parent)))
        {
            return false;
        }

        TriviumTelemetry.AddWebhookQueueDepth(_botName, 1);

        return true;
    }

    internal async IAsyncEnumerable<WebhookQueuedUpdate> ReadAllAsync(
        [EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(ct))
        {
            TriviumTelemetry.AddWebhookQueueDepth(_botName, -1);

            yield return item;
        }
    }

    internal void Complete()
    {
        _channel.Writer.TryComplete();
    }
}
