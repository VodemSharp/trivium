using System.Collections.Concurrent;

namespace Trivium.Hosting.Health;

/// <summary>
/// Records the live transport state of each polling bot so health checks can report it without reaching into the
/// receiving loops. Safe for concurrent reads and writes.
/// </summary>
internal sealed class BotHealthTracker
{
    private readonly ConcurrentDictionary<string, BotHealthState> _states = new(StringComparer.Ordinal);

    internal void Started(string botName)
    {
        _states.AddOrUpdate(
            botName,
            static _ => new BotHealthState(true, null, null, 0, null),
            static (_, state) => state with { IsRunning = true });
    }

    internal void Stopped(string botName)
    {
        _states.AddOrUpdate(
            botName,
            static _ => new BotHealthState(false, null, null, 0, null),
            static (_, state) => state with { IsRunning = false });
    }

    internal void Succeeded(string botName, DateTimeOffset at)
    {
        _states.AddOrUpdate(
            botName,
            static (_, timestamp) => new BotHealthState(true, timestamp, null, 0, null),
            static (_, state, timestamp) => state with
            {
                LastSuccessAt = timestamp,
                ConsecutiveFailures = 0
            },
            at);
    }

    internal void Failed(string botName, DateTimeOffset at, string error)
    {
        _states.AddOrUpdate(
            botName,
            _ => new BotHealthState(true, null, at, 1, error),
            (_, state) => state with
            {
                LastFailureAt = at,
                ConsecutiveFailures = state.ConsecutiveFailures + 1,
                LastError = error
            });
    }

    internal BotHealthState Get(string botName)
    {
        return _states.GetValueOrDefault(botName);
    }

    internal IReadOnlyDictionary<string, BotHealthState> Snapshot()
    {
        return new Dictionary<string, BotHealthState>(_states, StringComparer.Ordinal);
    }
}
