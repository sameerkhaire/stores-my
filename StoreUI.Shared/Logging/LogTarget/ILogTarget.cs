namespace StoreUI.Pages.Logging.LogTarget;

/// <summary>
/// Represents a destination for log entries (in-memory, file, external service, etc.).
/// Implementations are responsible for persisting and exporting log data.
/// </summary>
public interface ILogTarget
{
    /// <summary>
    /// Gets the unique name of the target.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Writes a single <see cref="LogEntry"/> to the target.
    /// </summary>
    /// <param name="entry">The entry to write.</param>
    /// <param name="ct">Cancellation token.</param>
    Task WriteAsync(LogEntry entry, CancellationToken ct = default);

    /// <summary>
    /// Returns an export fragment for the target (either text content or file paths).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A <see cref="LogExportFragment"/> describing exported content.</returns>
    Task<LogExportFragment> GetEntriesAsync(CancellationToken ct = default);

    /// <summary>
    /// Clears any stored log entries in the target.
    /// </summary>
    Task ClearAsync();
}

/// <summary>
/// A container describing exported log content from a single <see cref="ILogTarget"/>.
/// </summary>
public sealed class LogExportFragment
{
    /// <summary>
    /// The name of the target that produced this fragment.
    /// </summary>
    public string TargetName { get; init; } = string.Empty;

    /// <summary>
    /// Plain text content of the export (may be <c>null</c> if <see cref="Files"/> is populated).
    /// </summary>
    public string? TextContent { get; init; }

    /// <summary>
    /// File paths produced by the target (if any).
    /// </summary>
    public IReadOnlyList<string>? Files { get; init; }
}
