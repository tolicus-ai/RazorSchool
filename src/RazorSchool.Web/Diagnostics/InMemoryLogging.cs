using System.Diagnostics;

namespace RazorSchool.Web.Diagnostics;

public sealed record LogEntry(
    DateTime TimestampUtc,
    LogLevel Level,
    string Category,
    string Message,
    string? TraceId,
    string? Exception);

/// <summary>Ring buffer with the latest log entries, shown on the Diagnostics page. Singleton.</summary>
public sealed class InMemoryLogStore(TimeProvider clock)
{
    public const int Capacity = 200;

    private readonly Queue<LogEntry> _entries = new();
    private readonly Lock _gate = new();

    public void Add(LogLevel level, string category, string message, Exception? exception)
    {
        var entry = new LogEntry(
            clock.GetUtcNow().UtcDateTime,
            level,
            category,
            message,
            Activity.Current?.TraceId.ToHexString(),
            exception?.Message);

        lock (_gate)
        {
            _entries.Enqueue(entry);
            while (_entries.Count > Capacity)
            {
                _entries.Dequeue();
            }
        }
    }

    public IReadOnlyList<LogEntry> GetRecent(int max)
    {
        lock (_gate)
        {
            return _entries.Reverse().Take(max).ToList();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
        }
    }
}

/// <summary>
/// A custom logging provider. The alias lets appsettings.json filter it on its own:
/// <c>"Logging": { "InMemory": { "LogLevel": { "Default": "Warning", "RazorSchool": "Debug" } } }</c>
/// </summary>
[ProviderAlias("InMemory")]
public sealed class InMemoryLoggerProvider(InMemoryLogStore store) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new InMemoryLogger(categoryName, store);

    public void Dispose()
    {
    }

    private sealed class InMemoryLogger(string category, InMemoryLogStore store) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        // Filtering by level happens in the logging framework using the configured rules.
        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                store.Add(logLevel, category, formatter(state, exception), exception);
            }
        }
    }
}
