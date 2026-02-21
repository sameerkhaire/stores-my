namespace Common.Utility.Utils.Busy;

/// <summary>
/// Tracks nested busy scopes using an atomic counter.
/// </summary>
public class BusyState
{
    private long _count;

    /// <summary>
    /// Gets a value indicating whether one or more busy scopes are currently active.
    /// </summary>
    public bool IsBusy => Interlocked.Read(ref _count) > 0;

    /// <summary>
    /// Occurs when the state of the Busy object changes.
    /// </summary>
    public event Action? StateChanged;

    /// <summary>
    /// Raises the StateChanged event to notify subscribers of a change in state.
    /// </summary>
    private void RaiseChanged() => StateChanged?.Invoke();

    /// <summary>
    /// Marks the beginning of a busy scope by atomically incrementing the internal counter.
    /// </summary>
    public void Enter()
    {
        var newValue = Interlocked.Increment(ref _count);
        if (newValue < 0)
            Interlocked.Exchange(ref _count, 1);
        RaiseChanged();
    }

    /// <summary>
    /// Marks the end of a busy scope by atomically decrementing the internal counter.
    /// The counter is clamped to zero to avoid negative values.
    /// </summary>
    public void Exit()
    {
        var newValue = Interlocked.Decrement(ref _count);
        if (newValue <= 0)
            Interlocked.Exchange(ref _count, 0);
        RaiseChanged();
    }

    /// <summary>
    /// Begins a new disposable busy scope. The scope calls Enter on creation and Exit on disposal.
    /// </summary>
    /// <returns>A disposable scope to be used with using statements.</returns>
    public Scope BeginScope() => new(this);

    /// <summary>
    /// Disposable busy scope that increments the BusyState on creation and decrements it when disposed.
    /// </summary>
    public readonly struct Scope : IDisposable
    {
        private readonly BusyState _state;

        /// <summary>
        /// Initializes a new instance of the <see cref="Scope"/> structure and enters the busy state.
        /// </summary>
        /// <param name="state">The BusyState instance to manage.</param>
        public Scope(BusyState state)
        {
            _state = state;
            _state.Enter();
        }

        /// <summary>
        /// Exits the busy scope by calling <see cref="BusyState.Exit"/>.
        /// </summary>
        public void Dispose() => _state.Exit();
    }
}