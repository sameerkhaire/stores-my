using StoreUI.Pages.Services.Sharing;
using System.IO.Compression;

namespace Store.MAUI.Services.Sharing;

/// <summary>
/// MAUI implementation of <see cref="IShareService"/> using the platform <c>Share</c> API.
/// </summary>
public class MauiShareService : IShareService
{
    /// <summary>
    /// Shares the specified file using the platform share UI.
    /// </summary>
    /// <param name="filePath">Full path to the file that should be shared. If the file does not exist an exception is thrown.</param>
    /// <param name="title">Optional title for the share request.</param>
    /// <returns>A task that completes when the share request has been invoked.</returns>
    public async Task ShareFileAsync(string filePath, string? title = null)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            throw new FileNotFoundException("Cannot share file; file not found.", filePath);
        try { 
            var sdkLogFilePath = string.Empty;
    #if (ANDROID)
            sdkLogFilePath = NewBindingAndroid.DotNetBinding.Instance?.LogFilePath ?? string.Empty;
           // sdkLogFilePath += "/triPOSSDK.log";
    #endif
            if (!string.IsNullOrEmpty(sdkLogFilePath))
            {
                var shareFiles = new List<string>();
                shareFiles.Add(filePath);
                shareFiles.Add(sdkLogFilePath);
                await ShareFilesAsZipAsync(shareFiles, title);
            }
            else
            {
                await Share.RequestAsync(new ShareFileRequest
                {
                    Title = title ?? "Share File",
                    File = new ShareFile(filePath)
                });
            }
            }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sharing file: {ex.Message}");
            await Share.RequestAsync(new ShareFileRequest
            {
                Title = title ?? "Share File",
                File = new ShareFile(filePath)
            });
        }

    }

    // Share the list of files as a single zip archive
    public async Task ShareFilesAsZipAsync(List<string> filePaths, string? title = null)
    {
        if (filePaths == null || filePaths.Count == 0)
        {
            throw new ArgumentException("Cannot share files; file list is empty.", nameof(filePaths));
        }

        string zipFilePath = null;
        try
        {
            // Create the single ZIP file containing all logs/files
            zipFilePath = CreateTemporaryZip(filePaths);

            // Share the single ZIP file using ShareFileRequest
            await Share.RequestAsync(new ShareFileRequest
            {
                Title = title ?? "Share Archive",
                File = new ShareFile(zipFilePath) // Share just this one file
            });
        }
        finally
        {
          
        }
    }

    // Helper method to zip files
    public string CreateTemporaryZip(List<string> filePaths)
    {
        // Create a unique temporary path for the zip file
        string tempDir = FileSystem.CacheDirectory;
        string zipPath = Path.Combine(tempDir, $"LogsAndFiles_{DateTime.Now:yyyyMMddHHmmss}.zip");

        // Ensure the zip file is created clean
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        using (FileStream zipStream = File.Create(zipPath))
        {
            using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                foreach (var filePath in filePaths)
                {
                    if (File.Exists(filePath))
                    {
                        // Add the file to the archive using its original filename
                        archive.CreateEntryFromFile(filePath, Path.GetFileName(filePath));
                    }
                    else { 
                      Console.WriteLine($"File not found, skipping: {filePath}");
                    }
                }
            }
        }
        return zipPath;
     }
}
