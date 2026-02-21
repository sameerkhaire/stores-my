using Android.App;
using Android.Content;
using Android.Webkit;
using AUri = Android.Net.Uri;
using StoreUI.Pages.Interfaces;
using AEnvironment = Android.OS.Environment;

namespace Store.MAUI.Platforms.Android.Services;

/// <summary>
/// Provides an implementation of <see cref="IDownloadService"/> for Android using the system's DownloadManager.
/// </summary>
public class DownloadService : IDownloadService
{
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

    /// <summary>
    /// Gets the identifier for the most recent download operation initiated by the Android DownloadManager.
    /// This ID can be used to query the status or manage the download using Android's DownloadManager.
    /// </summary>
    /// <remarks>
    /// The value is set when <see cref="DownloadFromUrl(string)"/> successfully enqueues a download request.
    /// If the download request fails to enqueue, the value will be -1.
    /// </remarks>
    public static long DownloadId { get; set; } = -1;

    /// <summary>
    /// Initiates a file download from the specified URL using Android's DownloadManager.
    /// </summary>
    /// <param name="url">The URL to download the file from.</param>
    public void DownloadFromUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        try
        {
            // 1. Create an Uri from the URL string
            var uri = AUri.Parse(url);

            // 2. Get the file extension from the URL query parameters
            var fileExtension = uri?.GetQueryParameter("format");

            // 3. Create a DownloadManager.Request with the download URL
            var request = new DownloadManager.Request(uri);

            // 4. Set a title and description for the download notification
            var guessedFileName = URLUtil.GuessFileName(url, null, null);
            if (!string.IsNullOrEmpty(fileExtension) && guessedFileName != null)
            {
                var extIndex = guessedFileName.LastIndexOf('.');
                if (extIndex > 0)
                    guessedFileName = guessedFileName.Substring(0, extIndex) + $".{fileExtension}";
                else
                    guessedFileName += $".{fileExtension}";
            }
            request.SetTitle(guessedFileName);
            request.SetDescription("Downloading file...");

            // 5. Configure the notification visibility
            request.SetNotificationVisibility(DownloadVisibility.Visible);

            // 6. Set the destination directory for the downloaded file
            request.SetDestinationInExternalPublicDir(AEnvironment.DirectoryDownloads, guessedFileName);

            // 7. Enqueue the download with the system's DownloadManager
            var context = Platform.CurrentActivity ?? Platform.AppContext;
            var downloadManager = context.GetSystemService(Context.DownloadService) as DownloadManager;
            DownloadId = downloadManager?.Enqueue(request) ?? 0;
            if (DownloadId != 0)
            {
                OnDownloadStateChanged(DownloadId.ToString(), DownloadState.InProgress);
            }
        }
        catch (Exception ex)
        {
            // Handle any exceptions
            System.Diagnostics.Debug.WriteLine($"Error starting download: {ex.Message}");
        }
    }

    /// <summary>
    /// Releases resources used by the service. No resources to release in this implementation.
    /// </summary>
    public void Dispose() { }

    /// <summary>
    /// Raises the <see cref="DownloadStateChanged"/> event, notifying subscribers that the state of a download
    /// identified by <paramref name="downloadId"/> has changed to <paramref name="state"/>.
    /// </summary>
    /// <param name="downloadId">
    /// The identifier for the download whose state changed. This is passed through to
    /// <see cref="DownloadStateEventArgs"/> and may be an Android <c>long</c> value converted to <c>string</c>
    /// or any other identifier the implementation uses.
    /// </param>
    /// <param name="state">The new <see cref="DownloadState"/> value for the download.</param>
    /// <remarks>
    /// The method uses the null-conditional operator to safely invoke <see cref="DownloadStateChanged"/>.
    /// It does not perform validation on <paramref name="downloadId"/>; subscribers should handle unexpected
    /// or malformed identifiers. Callers should ensure this method is invoked on an appropriate thread
    /// if subscribers expect a particular synchronization context (UI thread, etc.).
    /// </remarks>
    internal void OnDownloadStateChanged(string downloadId, DownloadState state)
    {
        DownloadStateChanged?.Invoke(this, new DownloadStateEventArgs(downloadId, state));
    }
}
