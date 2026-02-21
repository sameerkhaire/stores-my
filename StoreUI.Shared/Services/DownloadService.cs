using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

public class DownloadService : IDownloadService
{
    public void DownloadFromUrl(string url) { }

    public void Dispose() { }

    /// <summary>
    /// Raised when the state of a download managed by this service changes (e.g. queued, running, completed, failed).
    /// </summary>
    /// <remarks>
    /// The current implementation enqueues downloads via Android's <c>DownloadManager</c> but does not yet
    /// invoke this event. To make it functional, register a <c>BroadcastReceiver</c> for
    /// <c>DownloadManager.ActionDownloadComplete</c>, query the download status, map it to a <see cref="DownloadState"/>,
    /// and raise the event with a new <see cref="DownloadStateEventArgs"/> instance.
    /// </remarks>
    /// <seealso cref="DownloadStateEventArgs"/>
    public event EventHandler<DownloadStateEventArgs>? DownloadStateChanged;
}
