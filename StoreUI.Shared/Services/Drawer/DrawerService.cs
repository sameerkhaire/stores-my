using Common.Utility.Comparers.Drawer;
using StoreApi;
using StoreInterface.Models.Drawer;
using StoreUI.Pages.Interfaces;
using System.Net;

namespace StoreUI.Pages.Services.Drawer;

/// <summary>
/// Default implementation of <see cref="IDrawerService"/> that maintains the current drawer state,
/// detects changes via a comparer and notifies subscribers when the state is updated.
/// </summary>
public class DrawerService : IDrawerService
{
    private readonly DrawerModelComparer _cmp = new();
    private DrawerModel? _current;
    private bool _disposed;
    private readonly IUsbPrinterService? _usbPrinterService;

    public DrawerService(IUsbPrinterService usbPrinterService)
    {
        _usbPrinterService = usbPrinterService;

        if (usbPrinterService != null)
            _usbPrinterService.OnPrinterStateChanged += OnPrinterStateChanged;
    }

    /// <summary>
    /// Gets the currently tracked drawer model, or <c>null</c> when none is set.
    /// </summary>
    public DrawerModel? CurrentDrawer => _current;

    /// <summary>
    /// Gets a value indicating whether the tracked drawer is open.
    /// </summary>
    public bool IsOpen => _current?.Open == true;

    /// <summary>
    /// Gets a value indicating whether the cash drawer is currently connected and available for use.
    /// </summary>
    public bool IsCashDrawerConnected { get; private set; }

    /// <summary>
    /// Gets the UTC time when the current drawer state was last applied from the server.
    /// </summary>
    public DateTime? LastSync { get; private set; }

    /// <summary>
    /// Raised when the drawer state changes. Subscribers receive previous and current state via <see cref="DrawerStateChangeArgs"/>.
    /// </summary>
    public event Action<DrawerStateChangeArgs>? DrawerStateChanged;

    /// <summary>
    /// Occurs when the state of the printer changes. Used to track cash drawer connectivity.
    /// </summary>
    public event EventHandler<PrinterStateEventArgs>? PrinterStateChanged;

    /// <summary>
    /// Applies the drawer state received from the server.
    /// Updates <see cref="CurrentDrawer"/> and raises <see cref="DrawerStateChanged"/> as needed.
    /// </summary>
    /// <param name="drawer">The drawer state to apply, or <c>null</c> to clear the state.</param>
    /// <param name="force">If true, forces applying the state even if it matches the current state.</param>
    /// <param name="reason">The reason for the state change. Defaults to <see cref="DrawerStateChangeReason.ServerSync"/>.</param>
    public void ApplyServerState(
        DrawerModel? drawer,
        bool force = false,
        DrawerStateChangeReason reason = DrawerStateChangeReason.ServerSync)
    {
        ThrowIfDisposed();

        var prev = _current;
        if (_cmp.Equals(prev, drawer) && !force)
        {
            _current = drawer;
            return;
        }

        _current = drawer;
        LastSync = DateTime.UtcNow;

        DrawerStateChanged?.Invoke(new DrawerStateChangeArgs
        {
            Previous = prev,
            Current = _current,
            Reason = reason
        });
    }

    /// <summary>
    /// Clears the current drawer state.
    /// </summary>
    /// <param name="reason">
    /// The reason for clearing the drawer state. Defaults to <see cref="DrawerStateChangeReason.ServerSync"/>.
    /// </param>
    public void Clear(DrawerStateChangeReason reason = DrawerStateChangeReason.ServerSync)
        => ApplyServerState(null, reason: reason);

    /// <summary>
    /// Synchronizes the local drawer state with the server.
    /// </summary>
    /// <param name="force">
    /// If true, forces applying the state even if it is considered equal to the current state.
    /// </param>
    public async Task SyncDrawer(bool force = false)
    {
        var response = await TerminalData.DataApi.DrawerGetCurrentOpen();

        if (response is { IsError: true, StatusCode: not HttpStatusCode.NotFound })
            return;

        //Note: Taking the lastest drawer for the consideration.
        var drawer = response.Data?.LastOrDefault() ?? new DrawerModel();
        ApplyServerState(drawer, force: force);
    }

    /// <summary>
    /// Ensures the local drawer state is synchronized with the server.
    /// </summary>
    public async Task EnsureSyncedAsync()
    {
        ThrowIfDisposed();

        if (LastSync.HasValue)
            return;

        await SyncDrawer();
    }

    /// <summary>
    /// Opens the connected cash drawer hardware.
    /// </summary>
    public void OpenCashDrawerHardware()
    {
        ThrowIfDisposed();

        try
        {
            if (IsCashDrawerConnected)
                _usbPrinterService?.OpenDrawer();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Exception while opening hardware drawer: {ex}");
        }
    }

    private void OnPrinterStateChanged(object? sender, PrinterStateEventArgs e)
    {
        IsCashDrawerConnected = e.State == PrinterState.Connected;
        PrinterStateChanged?.Invoke(this, e);
    }

    private void ThrowIfDisposed()
    {
        if (!_disposed)
            return;

        throw new ObjectDisposedException(nameof(DrawerService));
    }

    /// <summary>
    /// Releases resources used by the service. After disposal the service will throw an <see cref="ObjectDisposedException"/>
    /// when operations are attempted.
    /// </summary>
    public void Dispose()
    {
        _disposed = true;
        DrawerStateChanged = null;
    }
}