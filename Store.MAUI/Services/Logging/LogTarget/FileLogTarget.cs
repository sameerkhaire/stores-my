using StoreUI.Pages.Logging;
using StoreUI.Pages.Logging.LogTarget;

namespace Store.MAUI.Services.Logging.LogTarget;

/// <summary>
/// A log target that appends log entries to daily rotating files on the device storage.
/// Files are created under the provided base directory and retained for a configurable number of days.
/// </summary>
public class FileLogTarget : ILogTarget
{
    private readonly string _baseDirectory;
    private readonly int _retainDays;
    private readonly string _filePrefix;
    private readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// Gets the logical name of this log target.
    /// </summary>
    public string Name => "FileLog";

    /// <summary>
    /// Initializes a new instance of the <see cref="FileLogTarget"/> class.
    /// </summary>
    /// <param name="retainDays">Number of days to retain log files before attempting cleanup.</param>
    /// <param name="baseDirectory">Optional base directory for log files. If <c>null</c> the platform app data directory is used.</param>
    /// <param name="filePrefix">Prefix used for log file names (date suffix is appended).</param>
    public FileLogTarget(
        int retainDays = 7,
        string? baseDirectory = null,
        string filePrefix = "i3Store")
    {
        _baseDirectory = baseDirectory ?? FileSystem.Current.AppDataDirectory;
        _retainDays = retainDays;
        _filePrefix = filePrefix;
        Directory.CreateDirectory(_baseDirectory);
    }

    private string CurrentFilePath => Path.Combine(_baseDirectory, $"{_filePrefix}-{DateTime.UtcNow:yyyyMMdd}.log");

    /// <summary>
    /// Returns an export fragment that describes available log files for this target.
    /// The returned fragment contains file paths that can be used to read or share logs.
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A <see cref="LogExportFragment"/> containing matching files.</returns>
    public Task<LogExportFragment> GetEntriesAsync(CancellationToken ct = default)
    {
        var files = Directory.EnumerateFiles(_baseDirectory, $"{_filePrefix}-*.log")
            .ToList()
            .AsReadOnly();

        // Retention cleanup (non-blocking best effort)
        _ = Task.Run(() =>
        {
            try
            {
                var cutoff = DateTime.UtcNow.Date.AddDays(-_retainDays);
                foreach (var f in files)
                {
                    var name = Path.GetFileNameWithoutExtension(f);
                    var datePart = name.Split('-').LastOrDefault();
                    if (DateTime.TryParseExact(datePart, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None,
                            out var dt))
                    {
                        if (dt < cutoff)
                        {
                            File.Delete(f);
                        }
                    }
                }
            }
            catch
            {
                /* swallow */
            }
        }, ct);

        return Task.FromResult(new LogExportFragment
        {
            TargetName = Name,
            Files = files
        });
    }

    /// <summary>
    /// Appends a single log entry to the current daily log file.
    /// This method is thread-safe and uses an internal semaphore to serialize file writes.
    /// </summary>
    /// <param name="entry">The log entry to write.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task WriteAsync(LogEntry entry, CancellationToken ct = default)
    {
        var line = entry.ToString() + Environment.NewLine;
        await _lock.WaitAsync(ct).ConfigureAwait(false);

        try
        {
            await File.AppendAllTextAsync(CurrentFilePath, line, ct).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Clears stored log files for this target.
    /// </summary>
    /// <remarks>
    /// This target does not yet implement clearing and will throw <see cref="NotImplementedException"/>.
    /// </remarks>
    public async Task ClearAsync()
    {
        await _lock.WaitAsync().ConfigureAwait(false);

        try
        {
            var pattern = $"{_filePrefix}-*.log";
            foreach (var file in Directory.EnumerateFiles(_baseDirectory, pattern))
            {
                try
                {
                    if (string.Equals(file, CurrentFilePath, StringComparison.OrdinalIgnoreCase))
                    {
                        // Truncate today\'s file instead of deleting to avoid race with active writers.
                        await File.WriteAllTextAsync(file, string.Empty);
                    }
                    else
                    {
                        File.Delete(file);
                    }
                }
                catch
                {
                    // Ignore individual file errors to proceed with others.
                }
            }
        }
        finally
        {
            _lock.Release();
        }
    }
}