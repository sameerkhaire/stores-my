using StoreUI.Pages.Interfaces;

namespace Store.MAUI.Services
{
    public class ClipboardService : IClipboardService
    {
        /// <summary>
        /// Retrieves text data from the Clipboard asynchronously using MAUI's Clipboard.Default.
        /// </summary>
        /// <param name="cancellation">A cancellation token to observe while waiting for the task to complete. (Not used in this implementation.)</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the clipboard text, or null if unavailable.</returns>
        public Task<string?> GetTextAsync(CancellationToken cancellation = default) => Clipboard.Default.GetTextAsync();

        /// <summary>
        /// Sets the specified text data to the Clipboard asynchronously using MAUI's Clipboard.Default.
        /// </summary>
        /// <param name="text">The text to set on the clipboard.</param>
        /// <param name="cancellation">A cancellation token to observe while waiting for the task to complete. (Not used in this implementation.)</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task SetTextAsync(string text, CancellationToken cancellation = default) => Clipboard.Default.SetTextAsync(text);
    }
}
