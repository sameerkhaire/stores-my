using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// A lightweight timer scheduler that allows multiple periodic callbacks to be coalesced onto a single <see cref="System.Threading.Timer"/>.
/// </summary>
/// <param name="coalesceWindow">
/// Optional coalescing window used to allow small early firings to be grouped together (minimum resolution).
/// If null, a default of 5ms is used.
/// </param>
public sealed class TimerService(TimeSpan? coalesceWindow = null) : ITimerService
{
    private sealed class Entry
    {
        public Guid Id;
        public TimeSpan Interval;
        public DateTime NextDueUtc;
        public Func<Task> Callback = default!;
        public bool Removed;
        public bool OneShot;
    }

    private readonly List<Entry> _heap = []; // min-heap by NextDueUtc
    private readonly Dictionary<Guid, Entry> _index = new();
    private readonly object _lock = new();
    private static readonly TimeSpan MaxSupportedDueTime = TimeSpan.FromMilliseconds(uint.MaxValue - 2);

    private Timer? _timer;
    private bool _disposed;

    private readonly TimeSpan
        _minResolution = coalesceWindow ?? TimeSpan.FromMilliseconds(5); // optional coalescing window

    /// <summary>
    /// Gets the number of active subscriptions.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock) return _index.Count;
        }
    }

    /// <summary>
    /// Schedules a single one-shot asynchronous callback to run after the specified <paramref name="delay"/>.
    /// </summary>
    /// <param name="delay">The delay to wait before invoking the callback. Must be greater than <see cref="TimeSpan.Zero"/>.</param>
    /// <param name="callback">The asynchronous callback to invoke once after the delay.</param>
    /// <returns>A unique identifier for the scheduled callback that can be used to cancel it via <see cref="Unsubscribe"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="delay"/> is less than or equal to <see cref="TimeSpan.Zero"/>.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="callback"/> is null.</exception>
    public Guid ScheduleOneShot(TimeSpan delay, Func<Task> callback)
    {
        if (delay <= TimeSpan.Zero)
            delay = TimeSpan.Zero;
        
        // Clamp excessively large delays (defensive)
        if (delay > MaxSupportedDueTime)
            delay = MaxSupportedDueTime;

        return InternalSchedule(delay, callback, fireImmediately: false, oneShot: true);
    }

    /// <summary>
    /// Schedules a single asynchronous callback to run at the specified absolute UTC time.
    /// </summary>
    /// <param name="dueUtc">The UTC time when the callback should be invoked.</param>
    /// <param name="callback">The asynchronous callback to invoke at the specified time.</param>
    /// <returns>A unique identifier for the scheduled callback that can be used to cancel it via <see cref="Unsubscribe"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="callback"/> is null.</exception>
    public Guid ScheduleAt(DateTimeOffset dueUtc, Func<Task> callback)
    {
        var delay = dueUtc.UtcDateTime - DateTime.UtcNow;

        if (delay < TimeSpan.Zero)
            delay = TimeSpan.Zero;

        return ScheduleOneShot(delay, callback);
    }

    /// <summary>
    /// Subscribes a callback to run at the specified <paramref name="interval"/>.
    /// </summary>
    /// <param name="interval">The interval between invocations. Must be greater than <see cref="TimeSpan.Zero"/>.</param>
    /// <param name="callback">The asynchronous callback to invoke on each tick.</param>
    /// <param name="fireImmediately">If true, the callback will be invoked immediately (in addition to the scheduled intervals).</param>
    /// <returns>A <see cref="Guid"/> token that can be used to unsubscribe.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="interval"/> is less than or equal to <see cref="TimeSpan.Zero"/>.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="callback"/> is null.</exception>
    public Guid Subscribe(TimeSpan interval, Func<Task> callback, bool fireImmediately = false)
        => InternalSchedule(interval, callback, fireImmediately, oneShot: false);

    private Guid InternalSchedule(TimeSpan interval, Func<Task> callback, bool fireImmediately, bool oneShot)
    {
        if (interval <= TimeSpan.Zero && !oneShot)
            throw new ArgumentOutOfRangeException(nameof(interval));

        if (callback == null)
            throw new ArgumentNullException(nameof(callback));

        var now = DateTime.UtcNow;
        var id = Guid.NewGuid();
        var entry = new Entry
        {
            Id = id,
            Interval = interval <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(1) : interval,
            NextDueUtc = fireImmediately ? now : now + interval,
            Callback = callback,
            OneShot = oneShot
        };

        lock (_lock)
        {
            EnsureTimerInitialized();
            Insert(entry);
            _index[id] = entry;
            if (_heap[0] == entry)
                ArmTimerUnsafe();
        }

        if (fireImmediately)
            _ = RunCallbackSafe(entry.Callback);

        return id;
    }

    /// <summary>
    /// Unsubscribes the subscription identified by <paramref name="id"/>.
    /// </summary>
    /// <param name="id">The subscription token returned from <see cref="Subscribe"/>.</param>
    /// <returns>True if the subscription was found and marked for removal; otherwise false.</returns>
    public bool Unsubscribe(Guid id)
    {
        lock (_lock)
        {
            if (!_index.TryGetValue(id, out var entry))
                return false;
            entry.Removed = true; // lazy removal
            _index.Remove(id);
            return true;
        }
    }

    private void EnsureTimerInitialized()
    {
        if (_timer != null)
            return;

        _timer = new Timer(OnTimerFired, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    private void OnTimerFired(object? state)
    {
        List<Entry> due = [];

        lock (_lock)
        {
            if (_disposed)
                return;

            var now = DateTime.UtcNow;

            while (_heap.Count > 0)
            {
                var top = _heap[0];
                if (top.Removed)
                {
                    Pop();
                    continue;
                }

                // Coalesce: allow small early firing within _minResolution
                if (top.NextDueUtc - now > _minResolution)
                    break;

                // Due
                Pop();
                due.Add(top);

                // Reschedule with drift correction
                if (top is { Removed: false, OneShot: false })
                {
                    // If we are late, skip missed periods
                    var late = now - top.NextDueUtc;
                    if (late > TimeSpan.Zero)
                    {
                        var missed = (long)(late.Ticks / top.Interval.Ticks) + 1;
                        top.NextDueUtc += TimeSpan.FromTicks(top.Interval.Ticks * missed);
                    }
                    else
                    {
                        top.NextDueUtc += top.Interval;
                    }

                    Insert(top);
                }
            }

            // Rearm timer for next earliest (if any)
            if (_heap.Count > 0)
                ArmTimerUnsafe();
        }

        // Execute outside lock
        foreach (var entry in due.Where(entry => !entry.Removed)) 
            _ = RunCallbackSafe(entry.Callback);
    }

    private static async Task RunCallbackSafe(Func<Task> cb)
    {
        try
        {
            await cb();
        }
        catch
        {
            /* swallow/log */
        }
    }

    private void ArmTimerUnsafe()
    {
        if (_timer == null || _heap.Count == 0)
            return;

        var now = DateTime.UtcNow;
        var next = _heap[0].NextDueUtc;
        var dueIn = next <= now ? TimeSpan.Zero : next - now;
        _timer.Change(dueIn, Timeout.InfiniteTimeSpan);
    }

    // Heap helpers
    private void Insert(Entry e)
    {
        _heap.Add(e);
        HeapifyUp(_heap.Count - 1);
    }

    private void Pop()
    {
        var last = _heap.Count - 1;
        _heap[0] = _heap[last];
        _heap.RemoveAt(last);
        if (_heap.Count > 0)
            HeapifyDown(0);
    }

    private void HeapifyUp(int i)
    {
        while (i > 0)
        {
            var p = (i - 1) / 2;

            if (_heap[p].NextDueUtc <= _heap[i].NextDueUtc)
                break;

            (_heap[p], _heap[i]) = (_heap[i], _heap[p]);
            i = p;
        }
    }

    private void HeapifyDown(int i)
    {
        var n = _heap.Count;
        while (true)
        {
            var l = 2 * i + 1;
            var r = l + 1;
            var smallest = i;
            if (l < n && _heap[l].NextDueUtc < _heap[smallest].NextDueUtc)
                smallest = l;

            if (r < n && _heap[r].NextDueUtc < _heap[smallest].NextDueUtc)
                smallest = r;

            if (smallest == i)
                break;

            (_heap[i], _heap[smallest]) = (_heap[smallest], _heap[i]);
            i = smallest;
        }
    }

    /// <summary>
    /// Disposes the timer service and releases all resources. After disposal no further callbacks will be invoked.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed) return;
            _disposed = true;
            _timer?.Dispose();
            _heap.Clear();
            _index.Clear();
        }
    }
}