using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Trivium.Tests.Infrastructure;

/// <summary>Captures formatted log messages, exceptions and scope values across all logger categories.</summary>
internal sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _entries = new();

    internal IReadOnlyList<string> Entries => [.. _entries];

    internal string AllText => string.Join('\n', _entries);

    public ILogger CreateLogger(string categoryName)
    {
        return new CapturingLogger(categoryName, _entries);
    }

    public void Dispose()
    {
    }

    private sealed class CapturingLogger(string categoryName, ConcurrentQueue<string> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            entries.Enqueue($"scope {categoryName}: {state}");

            if (state is not IEnumerable<KeyValuePair<string, object?>> pairs)
            {
                return null;
            }

            foreach (var pair in pairs)
            {
                entries.Enqueue($"scope {pair.Key}={pair.Value}");
            }

            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            entries.Enqueue($"{logLevel} {categoryName} {eventId.Name}: {formatter(state, exception)}");

            if (exception is not null)
            {
                entries.Enqueue(exception.ToString());
            }
        }
    }
}
