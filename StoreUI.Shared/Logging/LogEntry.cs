using Microsoft.Extensions.Logging;

namespace StoreUI.Pages.Logging;

/// <summary>
/// Represents a single log entry emitted by the application.
/// </summary>
public class LogEntry
{
    /// <summary>
    /// UTC timestamp when the entry was created.
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// The severity level of the entry.
    /// </summary>
    public LogLevel Level { get; init; }

    /// <summary>
    /// The logging category (typically the logger category name).
    /// </summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>
    /// The formatted message for this entry.
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Optional exception associated with the entry.
    /// </summary>
    public Exception? Exception { get; init; }

    /// <summary>
    /// Produces a single-line (with optional exception block) representation of the log entry.
    /// </summary>
    /// <returns>String representation including timestamp, level, category and message.</returns>
    public override string ToString() =>
        $"{Timestamp:O} [{Level}] {Category} {Message}" +
           (Exception is null ? "" : Environment.NewLine + Exception);
}
