using Microsoft.AspNetCore.Components;
using StoreUI.Pages.Interfaces;
using TextCopy;

namespace Store.WebAssembly.Services
{
    public class ClipboardService : IClipboardService
    {
        private readonly IClipboard _clipboard;

        public ClipboardService(IClipboard clipboard)
        {
            _clipboard = clipboard ?? throw new ArgumentNullException(nameof(clipboard));
        }

        /// <summary>
        /// Retrieves text data from the Clipboard asynchronously.
        /// </summary>
        /// <param name="cancellation">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the clipboard text, or null if unavailable.</returns>
        public Task<string?>? GetTextAsync(CancellationToken cancellation = default) => _clipboard.GetTextAsync(cancellation);

        /// <summary>
        /// Clears the Clipboard and then adds the specified text data to it asynchronously.
        /// </summary>
        /// <param name="text">The text to set on the clipboard.</param>
        /// <param name="cancellation">A cancellation token to observe while waiting for the task to complete.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task? SetTextAsync(string text, CancellationToken cancellation = default) => _clipboard.SetTextAsync(text, cancellation);
    }
}
