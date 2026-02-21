using Microsoft.JSInterop;

namespace StoreUI.Pages.Services.Sharing;

/// <summary>
/// Browser (WebAssembly) implementation of <see cref="IShareService"/> that triggers a download via JS interop.
/// </summary>
/// <param name="jsRuntime">JS runtime used to invoke browser-side file download/share helpers.</param>
public class WebShareService(IJSRuntime jsRuntime) : IShareService
{

    /// <summary>
    /// Requests the browser to download or otherwise present the specified file for sharing.
    /// Because web apps cannot access arbitrary system files, this typically triggers a download of a server or blob URL.
    /// </summary>
    /// <param name="filePath">A URL or virtual path representing the file to download/share.</param>
    /// <param name="title">Optional title passed to the JS helper.</param>
    /// <returns>A task that completes when the JS interop call has been made.</returns>
    public async Task ShareFileAsync(string filePath, string? title = null)
    {
        // Web cannot access system files directly, so use a JS-based download trigger.
        await jsRuntime.InvokeVoidAsync("fileShareService.downloadFile", filePath, title ?? "Download File");
    }
}
