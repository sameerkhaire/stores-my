using System.Collections.Concurrent;
using System.Text;

namespace StoreUI.Pages.Logging.LogTarget;

/// <summary>
/// An <see cref="ILogTarget"/> implementation that keeps a bounded in-memory queue of <see cref="LogEntry"/>.
/// Useful for short-term retention or diagnostics UI.
/// </summary>
/// <param name="capacity">Maximum number of entries to retain in memory. Older entries are discarded.</param>
public sealed class InMemoryLogTarget(int capacity = 1000) : ILogTarget
{
    private readonly ConcurrentQueue<LogEntry> _queue = new();
    /// <summary>
    /// Gets the human-readable name of this target.
    /// </summary>
    public string Name => "InMemory";

    /// <summary>
    /// Returns a snapshot collection of the currently retained entries.
    /// </summary>
    public IReadOnlyCollection<LogEntry> Snapshot()
        => [.. _queue];

    /// <summary>
    /// Writes an entry into the in-memory queue; older entries are dropped when capacity is exceeded.
    /// </summary>
    /// <param name="entry">The entry to store.</param>
    /// <param name="ct">Cancellation token.</param>
    public Task WriteAsync(LogEntry entry, CancellationToken ct = default)
    {
        _queue.Enqueue(entry);
        while (_queue.Count > capacity && _queue.TryDequeue(out _)) { }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Produces a textual export of current entries.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A <see cref="LogExportFragment"/> with textual content.</returns>
    public Task<LogExportFragment> GetEntriesAsync(CancellationToken ct = default)
    {
        var sb = new StringBuilder();
        foreach (var e in _queue)
            sb.AppendLine(e.ToString());

        return Task.FromResult(new LogExportFragment
        {
            TargetName = Name,
            TextContent = sb.ToString()
        });
    }

    /// <summary>
    /// Clears all retained entries in this in-memory target.
    /// </summary>
    public Task ClearAsync()
    {
        _queue.Clear();
        return Task.CompletedTask;
    }
}