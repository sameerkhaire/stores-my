using Microsoft.JSInterop;
using StoreUI.Pages.Services;

namespace Store.WebAssembly
{
    public static class JsInteropEntrypoints
    {
        /// <summary>
        /// Provides static JS-invokable entry points for triggering background sync operations
        /// related to button layouts and item updates.
        /// </summary>
        /// <remarks>
        /// These methods are exposed to JavaScript via Blazor's <c>[JSInvokable]</c> attribute,
        /// allowing developers to trigger internal sync operations directly from the browser
        /// (e.g., through <c>window.DotNet.invokeMethodAsync</c>).
        ///
        /// The operations are launched using fire-and-forget <c>Task.Run</c> patterns inside
        /// a DI scope, ensuring they continue executing even if the user navigates away.
        /// </remarks>
        [JSInvokable("RunAllItemsSyncFromJS")]
        public static async Task RunAllItemsSyncFromJS()
        {
            using var scope = AppServices.Services.CreateScope();
            var sync = scope.ServiceProvider.GetRequiredService<ButtonLayoutSyncService>();
            _ = Task.Run(() => sync.RunAllItemsSyncAsync(CancellationToken.None));
            await Task.CompletedTask;
        }

        /// <summary>
        /// Triggers a background sync that updates a specific item across all button layouts.
        /// </summary>
        /// <param name="itemId">The ID of the item to sync.</param>
        /// <remarks>
        /// Like <see cref="RunAllItemsSyncFromJS"/>, this launches a scoped background task
        /// without blocking the JavaScript thread.
        /// Useful for syncing a single item after edit/update.
        /// </remarks>
        [JSInvokable("SyncSingleItemFromJS")]
        public static async Task SyncSingleItemFromJS(string itemId)
        {
            using var scope = AppServices.Services.CreateScope();
            var sync = scope.ServiceProvider.GetRequiredService<ButtonLayoutSyncService>();
            _ = Task.Run(() => sync.SyncSingleItemAcrossLayoutsAsync(itemId, CancellationToken.None));
            await Task.CompletedTask;
        }
    }
}
