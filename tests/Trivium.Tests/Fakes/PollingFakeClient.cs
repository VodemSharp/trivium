using System.Threading.Channels;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;

namespace Trivium.Tests.Fakes;

/// <summary>
/// A polling client that feeds queued <c>GetUpdates</c> batches and blocks when the queue is empty, so tests control
/// exactly when the receive loop advances.
/// </summary>
internal sealed class PollingFakeClient : DelegatingFakeTelegramBotClient
{
    private readonly Channel<Update[]> _batches = Channel.CreateUnbounded<Update[]>();
    private readonly List<int?> _offsets = [];

    private Exception? _nextFailure;
    private int _fatal;
    private int _getUpdatesCount;

    internal GetUpdatesRequest? LastGetUpdates { get; private set; }

    /// <summary>Gets the number of <c>GetUpdates</c> requests the receiver has made so far.</summary>
    internal int GetUpdatesCount => Volatile.Read(ref _getUpdatesCount);

    /// <summary>Gets the offset sent on each <c>GetUpdates</c> request, in order.</summary>
    internal IReadOnlyList<int?> GetUpdatesOffsets => _offsets;

    internal PollingFakeClient(long botId)
        : base(botId)
    {
    }

    internal void Enqueue(params Update[] updates)
    {
        if (!_batches.Writer.TryWrite(updates))
        {
            throw new InvalidOperationException("The polling fake client is closed.");
        }
    }

    internal void FailNext(Exception exception)
    {
        Interlocked.Exchange(ref _nextFailure, exception);
    }

    /// <summary>Makes the next poll return no batch, which the receiver treats as a fatal error.</summary>
    internal void FailFatal()
    {
        Interlocked.Exchange(ref _fatal, 1);
    }

    public override async Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        if (request is not GetUpdatesRequest getUpdates)
        {
            return await CreateNullResponse<T>();
        }

        LastGetUpdates = getUpdates;
        _offsets.Add(getUpdates.Offset);
        Interlocked.Increment(ref _getUpdatesCount);

        if (Interlocked.Exchange(ref _nextFailure, null) is { } failure)
        {
            throw failure;
        }

        if (Interlocked.Exchange(ref _fatal, 0) == 1)
        {
            return await CreateNullResponse<T>();
        }

        var updates = await _batches.Reader.ReadAsync(ct);

        await RaiseResponseAsync(getUpdates, ct);

        return (T)(object)updates;
    }

    private static Task<T> CreateNullResponse<T>()
    {
        object response = Task.FromResult<T?>(default);

        return (Task<T>)response;
    }
}
