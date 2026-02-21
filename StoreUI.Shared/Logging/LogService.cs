using Microsoft.Extensions.Logging;
using StoreUI.Pages.Logging.LogTarget;
using System.Collections.Concurrent;

namespace StoreUI.Pages.Logging;

/// <summary>
/// Central logging service that creates <see cref="ILogger"/> instances and dispatches <see cref="LogEntry"/> to configured targets.
/// </summary>
/// <param name="configuration">The <see cref="LoggingConfiguration"/> describing routing rules and targets.</param>
public class LogService(LoggingConfiguration configuration) : ILogService
{
    private readonly ConcurrentDictionary<string, InternalLogger> _loggers = new();

    private readonly AsyncLocal<Stack<string>> _scopes = new();

    /// <summary>
    /// Raised when a log entry has been written to one or more targets.
    /// </summary>
    public event Action<LogEntry>? EntryWritten;

    /// <summary>
    /// The active logging configuration used by this service.
    /// </summary>
    public LoggingConfiguration Configuration { get; } = configuration;

    /// <summary>
    /// Creates or returns an <see cref="ILogger"/> for the specified category name.
    /// </summary>
    /// <param name="categoryName">Logger category name.</param>
    /// <returns>An <see cref="ILogger"/> instance.</returns>
    public ILogger CreateLogger(string categoryName)
        => _loggers.GetOrAdd(categoryName, cat => new InternalLogger(cat, this));

    private async ValueTask DispatchAsync(LogEntry entry)
    {
        // Match rules
        var targets = Configuration.Rules.Where(r => r.Matches(entry.Category, entry.Level))
            .Select(r => r.Target)
            .Distinct()
            .ToList();

        foreach (var t in targets)
        {
            try
            {
                await t.WriteAsync(entry);
            }
            catch
            {
                // swallow target failures to not bring app down
            }
        }

        EntryWritten?.Invoke(entry);
    }

    /// <summary>
    /// Collects exported fragments from all configured log targets.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>List of fragments from each target.</returns>
    public async Task<IReadOnlyList<LogExportFragment>> CollectFragmentsAsync(CancellationToken ct = default)
    {
        var targets = Configuration.Rules.Select(r => r.Target).Distinct().ToList();
        var tasks = targets.Select(t => t.GetEntriesAsync(ct));
        return (await Task.WhenAll(tasks)).ToList();
    }

    /// <summary>
    /// Disposes the provider and clears created logger references.
    /// </summary>
    public void Dispose()
    {
        _loggers.Clear();
    }

    private sealed class InternalLogger(string category, LogService owner) : ILogger
    {
        IDisposable ILogger.BeginScope<TState>(TState state)
        {
            var stack = owner._scopes.Value ??= new Stack<string>();
            stack.Push(state.ToString() ?? string.Empty);
            return new PopOnDispose(stack);
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) 
                return;

            var entry = new LogEntry
            {
                Level = logLevel,
                Category = category,
                Exception = exception,
                Message = formatter(state, exception)
            };

            _ = owner.DispatchAsync(entry);
        }

        public bool IsEnabled(LogLevel logLevel)
             => owner.Configuration.Rules.Any(r => r.Matches(category, logLevel));

        private sealed class PopOnDispose(Stack<string> stack) : IDisposable
        {
            private bool _disposed;

            public void Dispose()
            {
                if (_disposed) return;
                if (stack.Count > 0) stack.Pop();
                _disposed = true;
            }
        }
    }
}
