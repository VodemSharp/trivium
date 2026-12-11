using Microsoft.Extensions.Logging;

namespace Trivium.Tests.Hosting.Logging;

/// <summary>
/// An <see cref="ILogger{T}"/> that records the scopes opened on it and whether each was disposed, so a test can assert
/// the per-update structured log scope without a full logging provider.
/// </summary>
internal sealed class ScopeCapturingLogger<T> : ILogger<T>
{
    private readonly List<CapturedScope> _scopes = [];

    internal IReadOnlyList<CapturedScope> Scopes => _scopes;

    public IDisposable BeginScope<TState>(TState state)
        where TState : notnull
    {
        var scope = new CapturedScope(state as IReadOnlyList<KeyValuePair<string, object?>>);

        _scopes.Add(scope);

        return scope;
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
    }

    /// <summary>One scope captured by the logger.</summary>
    internal sealed class CapturedScope(IReadOnlyList<KeyValuePair<string, object?>>? values) : IDisposable
    {
        internal IReadOnlyList<KeyValuePair<string, object?>> Values { get; } = values ?? [];

        internal bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }
}
