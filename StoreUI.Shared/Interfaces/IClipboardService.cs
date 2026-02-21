namespace StoreUI.Pages.Interfaces
{
    public interface IClipboardService
    {
        //
        // Summary:
        //     Retrieves text data from the Clipboard.
        Task<string?>? GetTextAsync(CancellationToken cancellation = default(CancellationToken));

        //
        // Summary:
        //     Clears the Clipboard and then adds text data to it.
        Task? SetTextAsync(string text, CancellationToken cancellation = default(CancellationToken));
    }
}
