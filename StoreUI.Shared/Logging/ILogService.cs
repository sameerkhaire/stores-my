using StoreUI.Pages.Logging.LogTarget;

namespace StoreUI.Pages.Logging;

/// <summary>
/// Provides a logging service that acts as an <see cref="Microsoft.Extensions.Logging.ILoggerProvider"/>
/// and exposes application-level logging configuration and export/collection features.
/// </summary>
public interface ILogService : Microsoft.Extensions.Logging.ILoggerProvider
{
    /// <summary>
    /// Raised whenever a <see cref="LogEntry"/> has been written to one or more targets.
    /// </summary>
    event Action<LogEntry>? EntryWritten;

    /// <summary>
    /// Gets the runtime logging configuration that controls routing of log entries to targets.
    /// </summary>
    LoggingConfiguration Configuration { get; }

    /// <summary>
    /// Collects log export fragments from all configured log targets.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A read-only list of <see cref="LogExportFragment"/> representing target exports.</returns>
    Task<IReadOnlyList<LogExportFragment>> CollectFragmentsAsync(CancellationToken ct = default);
}
