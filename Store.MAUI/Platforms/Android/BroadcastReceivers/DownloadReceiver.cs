using Android.App;
using Android.Content;
using Android.Widget;
using AUri = Android.Net.Uri;
using StoreUI.Pages.Interfaces;
using Store.MAUI.Platforms.Android.Services;

namespace Store.MAUI.Platforms.Android.BroadcastReceivers;

/// <summary>
/// BroadcastReceiver that listens for completed downloads initiated via <see cref="DownloadManager"/>.
/// When the specific tracked download (stored in <see cref="DownloadService.DownloadId"/>) finishes
/// successfully, it attempts to open the downloaded file using an appropriate app chosen by the user.
/// </summary>
/// <remarks>
/// Pseudocode / Plan:
/// 1. Validate context and intent; return early if null.
/// 2. Extract download id from intent (DownloadManager.ExtraDownloadId).
/// 3. Ensure id matches the one we are tracking in DownloadService.DownloadId; otherwise ignore.
/// 4. Reset the stored DownloadId (to avoid handling it again).
/// 5. Acquire DownloadManager system service; if unavailable, show toast and exit.
/// 6. Build a query filtered by the received download id.
/// 7. Execute query:
///    - If cursor null or empty -> toast + exit.
/// 8. Retrieve column indices for status, local uri, and mime type:
///    - If any missing -> toast + exit.
/// 9. Check status == Successful:
///    - If not -> toast + exit.
/// 10. Read file local URI string and MIME type:
///     - If missing/blank -> toast + exit.
/// 11. Parse the URI and build an ACTION_VIEW intent with read permission + NEW_TASK.
/// 12. Wrap in chooser and verify at least one activity can handle it:
///     - If yes -> start activity.
///     - If no -> toast indicating no app can open the file.
/// 13. Catch any exception during URI parse / intent launch and show toast with error.
/// </remarks>
public class DownloadReceiver : BroadcastReceiver
{
    /// <summary>
    /// Handles the broadcast indicating that a download has completed.
    /// </summary>
    /// <param name="context">Android context provided by the system.</param>
    /// <param name="intent">Intent carrying the download completion information.</param>
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context == null || intent == null)
            return;

        // Extract the download ID from the broadcast and ensure it matches the one we are tracking.
        var receivedDownloadId = intent.GetLongExtra(DownloadManager.ExtraDownloadId, -1);
        if (receivedDownloadId <= 0 || receivedDownloadId != DownloadService.DownloadId)
            return;

        // Reset the stored download id to avoid duplicate handling.
        DownloadService.DownloadId = -1;

        if (context.GetSystemService(Context.DownloadService) is not DownloadManager downloadManager)
        {
            Toast.MakeText(context, "Download manager unavailable.", ToastLength.Short).Show();
            return;
        }

        var query = new DownloadManager.Query().SetFilterById(receivedDownloadId);

        using var cursor = downloadManager.InvokeQuery(query);
        if (cursor == null || !cursor.MoveToFirst())
        {
            Toast.MakeText(context, "Download info not found.", ToastLength.Short).Show();
            return;
        }

        // Obtain column indices; if any missing, abort gracefully.
        var statusIndex = cursor.GetColumnIndex(DownloadManager.ColumnStatus);
        var uriIndex = cursor.GetColumnIndex(DownloadManager.ColumnLocalUri);
        var mimeTypeIndex = cursor.GetColumnIndex(DownloadManager.ColumnMediaType);

        if (statusIndex is -1 || uriIndex is -1 || mimeTypeIndex is -1)
        {
            Toast.MakeText(context, "Incomplete download data.", ToastLength.Short).Show();
            return;
        }

        var downloadService = IPlatformApplication.Current?.Services?.GetService<IDownloadService>() as DownloadService;

        // Ensure download succeeded.
        if (cursor.GetInt(statusIndex) != (int)DownloadStatus.Successful)
        {
            Toast.MakeText(context, "Download failed.", ToastLength.Short).Show();
            downloadService?.OnDownloadStateChanged(receivedDownloadId.ToString(), DownloadState.Failed);
            return;
        }
        
        downloadService?.OnDownloadStateChanged(receivedDownloadId.ToString(), DownloadState.Completed);

        var fileUriString = cursor.GetString(uriIndex);
        var mimeType = cursor.GetString(mimeTypeIndex);

        if (string.IsNullOrWhiteSpace(fileUriString) || string.IsNullOrWhiteSpace(mimeType))
        {
            Toast.MakeText(context, "File data missing.", ToastLength.Short).Show();
            return;
        }

        try
        {
            var file = new Java.IO.File(AUri.Parse(fileUriString).Path);
            var fileUri = FileProvider.GetUriForFile(context, $"{context.PackageName}.fileprovider", file);

            var openFileIntent = new Intent(Intent.ActionView)
                .SetDataAndType(fileUri, mimeType)
                .AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);

            var chooserIntent = Intent.CreateChooser(openFileIntent, "Open file with...");
            if (openFileIntent.ResolveActivity(context.PackageManager) != null)
            {
                context.StartActivity(chooserIntent);
            }
            else
            {
                Toast.MakeText(context, "No app available to open this file.", ToastLength.Long).Show();
            }
        }
        catch (Exception ex)
        {
            Toast.MakeText(context, $"Unable to open file: {ex.Message}", ToastLength.Long).Show();
        }
    }
}
