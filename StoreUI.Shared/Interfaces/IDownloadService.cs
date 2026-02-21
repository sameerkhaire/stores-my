using System;

namespace StoreUI.Pages.Interfaces
{
    /// <summary>
    /// Represents the high-level state of a download operation.
    /// </summary>
    public enum DownloadState
    {
        /// <summary>
        /// The download has not been started.
        /// </summary>
        NotStarted,

        /// <summary>
        /// The download is currently in progress.
        /// </summary>
        InProgress,

        /// <summary>
        /// The download completed successfully.
        /// </summary>
        Completed,

        /// <summary>
        /// The download failed.
        /// </summary>
        Failed
    }

    /// <summary>
    /// Event data describing a change in the state of a download.
    /// </summary>
    public class DownloadStateEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the download identifier associated with the event.
        /// Note: The property name remains as declared in the API: "DonwloadId".
        /// </summary>
        public string DonwloadId { get; }

        /// <summary>
        /// Gets the updated <see cref="DownloadState"/> for the download.
        /// </summary>
        public DownloadState State { get; }

        /// <summary>
        /// Initializes a new instance of <see cref="DownloadStateEventArgs"/>.
        /// </summary>
        /// <param name="downloadId">The identifier for the download that changed state.</param>
        /// <param name="state">The new state of the download.</param>
        public DownloadStateEventArgs(string downloadId, DownloadState state)
        {
            State = state;
            DonwloadId = downloadId;
        }
    }

    /// <summary>
    /// Defines a service for downloading content from a specified URL.
    /// Implementations are responsible for managing any native resources and should
    /// release them in <see cref="IDisposable.Dispose"/>.
    /// </summary>
    public interface IDownloadService : IDisposable
    {
        /// <summary>
        /// Initiates a download from the provided <paramref name="url"/>.
        /// Implementations should validate the URL and start the download process,
        /// raising <see cref="DownloadStateChanged"/> as the download progresses.
        /// </summary>
        /// <param name="url">The URL to download content from. Must be a well-formed absolute URI.</param>
        void DownloadFromUrl(string url);

        /// <summary>
        /// Raised when the state of a download managed by this service changes
        /// (for example: queued, running, completed, failed).
        /// </summary>
        /// <remarks>
        /// The current project contains an implementation that enqueues downloads via
        /// Android's <c>DownloadManager</c> but does not yet invoke this event.
        /// To make it functional on Android:
        /// 1. Register a <c>BroadcastReceiver</c> for <c>DownloadManager.ActionDownloadComplete</c>.
        /// 2. Query the download status from the <c>DownloadManager</c>.
        /// 3. Map the platform-specific status to <see cref="DownloadState"/>.
        /// 4. Raise this event with a new <see cref="DownloadStateEventArgs"/> instance.
        /// 
        /// Subscribers should be prepared for this event to be invoked on platform-specific threads;
        /// marshal to the UI thread if required.
        /// </remarks>
        /// <seealso cref="DownloadStateEventArgs"/>
        event EventHandler<DownloadStateEventArgs>? DownloadStateChanged;
    }
}
