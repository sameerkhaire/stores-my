using Foundation;
using QuickLook;
using StoreUI.Pages.Interfaces;
using UIKit;

namespace Store.MAUI.Platforms.iOS.Services;

/// <summary>
/// Provides file download functionality for iOS, saving files to the device and previewing them using Quick Look.
/// Implements <see cref="IDownloadService"/>.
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
    /// Downloads a file from the specified URL, saves it to the device, and opens it with Quick Look upon completion.
    /// </summary>
    /// <param name="url">The URL of the file to download.</param>
    public void DownloadFromUrl(string url)
    {
        var configuration = NSUrlSessionConfiguration.CreateBackgroundSessionConfiguration("DownloadFileSession");
        var sessionDelegate = new DownloadDelegate
        {
            OnDownloadError = (errorMessage) =>
            {
                OnDownloadStateChanged(url, DownloadState.Failed);
                Console.WriteLine($@"Download error: {errorMessage}");
            },
            OnDownloadCompleted = (filePath) =>
            {
                OnDownloadStateChanged(url, DownloadState.Completed);

                // The file has been saved. Now, open it with Quick Look.
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    // Create the QuickLook controller
                    var previewController = new QLPreviewController();
                    previewController.DataSource = new QlFilePreviewControllerDataSource(filePath);

                    // Get the main UIViewController to present from
                    var rootViewController = GetRootViewController();
                    if (rootViewController != null)
                    {
                        rootViewController.PresentViewController(previewController, true, null);
                    }
                });
            },
        };
        var session = NSUrlSession.FromConfiguration(configuration, sessionDelegate, NSOperationQueue.MainQueue);
        var downloadTask = session.CreateDownloadTask(new NSUrl(url.ToString()));
        downloadTask.Resume();
        OnDownloadStateChanged(url, DownloadState.InProgress);
    }

    /// <summary>
    /// Disposes resources. No resources to dispose in this implementation.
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

    /// <summary>
    /// Helper method to get the root view controller for presenting UI.
    /// </summary>
    /// <returns>The root <see cref="UIViewController"/> if available; otherwise, null.</returns>
    private UIViewController? GetRootViewController()
    {
        UIWindow? window = null;

        if (UIDevice.CurrentDevice.CheckSystemVersion(15, 0))
        {
            // iOS 15+ - use UIWindowScene.Windows
            window = UIApplication.SharedApplication
                .ConnectedScenes
                .OfType<UIWindowScene>()
                .SelectMany(scene => scene.Windows)
                .FirstOrDefault(w => w.IsKeyWindow);
        }
        else
        {
            // iOS < 15 - use UIApplication.Windows
#pragma warning disable CA1422 // Suppress obsolete warning for older iOS versions
            window = UIApplication.SharedApplication.Windows.FirstOrDefault(w => w.IsKeyWindow);
#pragma warning restore CA1422
        }

        if (window == null) return null;

        var root = window.RootViewController;
        while (root?.PresentedViewController != null)
        {
            root = root.PresentedViewController;
        }
        return root;
    }

    /// <summary>
    /// Delegate for handling download events from <see cref="NSUrlSession"/>.
    /// </summary>
    public class DownloadDelegate : NSObject, INSUrlSessionDownloadDelegate
    {
        /// <summary>
        /// Invoked when a download error occurs.
        /// </summary>
        public Action<string>? OnDownloadError;

        /// <summary>
        /// Invoked when a download completes successfully.
        /// </summary>
        public Action<string>? OnDownloadCompleted;

        /// <summary>
        /// Called when a download finishes. Moves the file to the documents directory and notifies completion.
        /// </summary>
        public void DidFinishDownloading(NSUrlSession session, NSUrlSessionDownloadTask downloadTask, NSUrl location)
        {
            try
            {
                // Get a path to the Documents directory
                var documents = NSFileManager.DefaultManager.GetUrls(NSSearchPathDirectory.DocumentDirectory, NSSearchPathDomain.User)[0];
                var destinationPath = documents.Append("receipts", true);

                // Ensure the directory exists
                if (!NSFileManager.DefaultManager.CreateDirectory(destinationPath, true, null, out var error))
                {
                    OnDownloadError?.Invoke($"Failed to create directory: {error.LocalizedDescription}");
                }

                // Move the file from the temporary location to the persistent directory
                var newFilePath = destinationPath.Append(downloadTask.Response?.SuggestedFilename ?? string.Empty, false);
                if (!string.IsNullOrEmpty(newFilePath.Path) && NSFileManager.DefaultManager.FileExists(newFilePath.Path))
                {
                    NSFileManager.DefaultManager.Remove(newFilePath, out error);
                }
                NSFileManager.DefaultManager.Move(location, newFilePath, out error);

                if (error == null && !string.IsNullOrEmpty(newFilePath.Path))
                {
                    // Notify that the download is complete
                    OnDownloadCompleted?.Invoke(newFilePath.Path);
                }

                if (error != null)
                {
                    // Notify that there was an error during the move operation
                    OnDownloadError?.Invoke(error.LocalizedDescription);
                }
            }
            catch (Exception ex)
            {
                // Handle any exceptions
                var errorMessage = $"Error moving downloaded file: {ex.Message}";
                Console.WriteLine(errorMessage);
                OnDownloadError?.Invoke(errorMessage);
            }
        }

        /// <summary>
        /// Called periodically to report download progress.
        /// </summary>
        public void DidWriteData(NSUrlSession session, NSUrlSessionDownloadTask downloadTask, long bytesWritten, long totalBytesWritten, long totalBytesExpectedToWrite)
        {
            // Optional: Update progress UI
            var progress = (double)totalBytesWritten / totalBytesExpectedToWrite;
            System.Diagnostics.Debug.WriteLine($"Download progress: {progress:P}");
        }

        /// <summary>
        /// Called when a download task completes with an error.
        /// </summary>
        public void DidCompleteWithError(NSUrlSession session, NSUrlSessionTask task, NSError? error)
        {
            if (error != null)
            {
                OnDownloadError?.Invoke(error.LocalizedDescription);
            }
        }
    }

    /// <summary>
    /// Represents a file item for Quick Look preview.
    /// </summary>
    public class QlFilePreviewItem : QLPreviewItem
    {
        private readonly NSUrl _url;
        private readonly string _title;

        /// <summary>
        /// Initializes a new instance of <see cref="QlFilePreviewItem"/>.
        /// </summary>
        /// <param name="title">The title of the file.</param>
        /// <param name="url">The URL of the file.</param>
        public QlFilePreviewItem(string title, NSUrl url)
        {
            _url = url;
            _title = title;
        }

        /// <inheritdoc/>
        public override NSUrl PreviewItemUrl => _url;

        /// <inheritdoc/>
        public override string PreviewItemTitle => _title;
    }

    /// <summary>
    /// Data source for <see cref="QLPreviewController"/> to preview a single file.
    /// </summary>
    public class QlFilePreviewControllerDataSource : QLPreviewControllerDataSource
    {
        private string _filePath;

        /// <summary>
        /// Initializes a new instance of <see cref="QlFilePreviewControllerDataSource"/>.
        /// </summary>
        /// <param name="filePath">The path of the file to preview.</param>
        public QlFilePreviewControllerDataSource(string filePath)
        {
            _filePath = filePath;
        }

        /// <inheritdoc/>
        public override nint PreviewItemCount(QLPreviewController controller) => 1;

        /// <inheritdoc/>
        public override IQLPreviewItem GetPreviewItem(QLPreviewController controller, nint index)
        {
            return new QlFilePreviewItem(Path.GetFileName(_filePath), NSUrl.FromFilename(_filePath));
        }
    }
}
