using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace StoreUI.Pages.Services
{
    /// <summary>
    /// Interface representing a background item sync queue for scheduling item syncs across all button layouts.
    /// </summary>
    public interface IBackgroundSyncQueue
    {
        /// <summary>
        /// Enqueues a request to sync the specified item ID in the background.
        /// If the item is already scheduled for sync, it will be skipped to avoid duplicates.
        /// </summary>
        /// <param name="itemId">The ID of the item to sync.</param>
        void EnqueueItemSync(string itemId);
    }

    /// <summary>
    /// A background worker queue that handles syncing individual items across all button layouts
    /// without blocking the UI thread or requiring immediate execution.
    /// </summary>
    /// <remarks>
    /// This queue ensures that only one sync per item runs at a time (no duplicates),
    /// and handles execution safely using scoped dependency injection.
    ///
    /// The worker loop listens on an unbounded <see cref="Channel{T}"/> and processes
    /// each item ID using a <see cref="ButtonLayoutSyncService"/> instance from a new scope.
    ///
    /// Sync operations have a timeout of 2 minutes to avoid hanging the background thread.
    /// </remarks>
    public sealed class BackgroundSyncQueue : IBackgroundSyncQueue
    {
        private readonly Channel<string> _channel = Channel.CreateUnbounded<string>();
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BackgroundSyncQueue> _logger;
        private readonly HashSet<string> _inQueue = new(StringComparer.OrdinalIgnoreCase);

        public BackgroundSyncQueue(IServiceScopeFactory scopeFactory,
                                   ILogger<BackgroundSyncQueue> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;

            // start the single worker loop
            _ = Task.Run(WorkerLoop);
        }

        public void EnqueueItemSync(string itemId)
        {
            // coalesce duplicates: if already scheduled, do nothing
            lock (_inQueue)
            {
                if (_inQueue.Contains(itemId)) return;
                _inQueue.Add(itemId);
            }

            _ = _channel.Writer.WriteAsync(itemId);
        }

        private async Task WorkerLoop()
        {
            await foreach (var itemId in _channel.Reader.ReadAllAsync())
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var sync = scope.ServiceProvider.GetRequiredService<ButtonLayoutSyncService>();

                    using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
                    await sync.SyncSingleItemAcrossLayoutsAsync(itemId, cts.Token);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogDebug("Background item sync canceled/timed out for {ItemId}", itemId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Background item sync failed for {ItemId}", itemId);
                }
                finally
                {
                    lock (_inQueue) _inQueue.Remove(itemId);
                }
            }
        }
    }
}
