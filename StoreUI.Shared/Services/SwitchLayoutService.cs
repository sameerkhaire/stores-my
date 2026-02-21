using Common.Utility.Models.ScreenLayoutModels;
using StoreApi;
using StoreInterface.Models.Screen;
using StoreInterface.Models.Terminal;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Services;

/// <summary>
/// Provides methods and properties for switching and managing terminal layouts.
/// </summary>
public class SwitchLayoutService(IAppStorageService appStorageService) : ISwitchLayoutService
{
    private bool _open;

    /// <summary>
    /// Gets or sets a value indicating whether the layout switcher is open.
    /// </summary>
    public bool Open
    {
        get => _open;
        set
        {
            if (_open == value)
                return;

            _open = value;
            OnOpenChanged?.Invoke();
        }
    }

    /// <inheritdoc/>
    public event Func<Task>? OnOpenChanged;

    private List<DashboardLayoutDetail> Layouts { get; set; } = [];

    private string _selectedLayoutId = string.Empty;

    /// <summary>
    /// Gets the currently selected layout ID.
    /// </summary>
    public string SelectedLayoutId
    {
        get => _selectedLayoutId;
        private set
        {
            if (_selectedLayoutId == value)
                return;

            _selectedLayoutId = value;
            OnSelectedLayoutChanged?.Invoke();
        }
    }

    /// <inheritdoc/>
    public event Func<Task>? OnSelectedLayoutChanged;
    
    private bool _isRefreshing;

    /// <summary>
    /// Gets a value indicating whether the layout data is currently refreshing.
    /// </summary>
    public bool IsRefreshing
    {
        get => _isRefreshing;
        private set
        {
            if (_isRefreshing == value)
                return;

            _isRefreshing = value;
            OnRefreshStateChanged?.Invoke();
        }
    }
    
    /// <inheritdoc/>
    public event Func<Task>? OnRefreshStateChanged;

    /// <summary>
    /// Gets the dashboard layouts filtered by the current terminal.
    /// </summary>
    public List<DashboardLayoutDetail> TerminalLayouts =>
        Layouts
            .Where(d => Terminal.ScreenLayoutIds.Contains(d.ScreenLayoutId))
            .ToList();

    private TerminalModel Terminal { get; set; } = new();

    /// <summary>
    /// Indicates whether the switch layout service has completed initialization.
    /// </summary>
    public bool IsInitialized { get; private set; }

    /// <summary>
    /// Initializes the layout service asynchronously.
    /// </summary>
    /// <param name="force">Force to load dashboard layouts from the api.</param>
    public async Task InitialiseAsync(bool force = false)
    {
        if (force)
            await IsBusyFor(LoadLayoutsFromApiAsync);
        else
            await IsBusyFor(LoadDashboardLayoutConfigsAsync);

        IsInitialized = true;
    }

    /// <summary>
    /// Refreshes the layout data asynchronously.
    /// </summary>
    public async Task RefreshAsync()
    {
        await IsBusyFor(LoadLayoutsFromApiAsync);
    }

    /// <summary>
    /// Toggles the <see cref="Open"/> state.
    /// </summary>
    public void ToggleOpen()
    {
        Open = !Open;
    }

    /// <summary>
    /// Updates the selected layout asynchronously.
    /// </summary>
    /// <param name="screenLayoutId">The ID of the layout to select.</param>
    public async Task UpdateSelectedLayoutAsync(string screenLayoutId)
    {
        if (string.IsNullOrEmpty(screenLayoutId))
            return;

        await appStorageService.SetItemAsync(
            AppConstants.SessionStorageKeys.DashboardLayoutId,
            screenLayoutId);

        SelectedLayoutId = screenLayoutId;
    }

    /// <summary>
    /// Loads dashboard layout configs from session or API.
    /// </summary>
    private async Task LoadDashboardLayoutConfigsAsync()
    {
        await LoadDashboardLayoutsFromSessionAsync();

        if (TerminalLayouts.Count > 0)
        {
            await LoadSelectedLayoutId();
            await EnsureDefaultSelectedLayoutAsync();
        }
        else
        {
            await LoadLayoutsFromApiAsync();
        }
    }

    /// <summary>
    /// Loads dashboard layouts from session storage.
    /// </summary>
    private async Task LoadDashboardLayoutsFromSessionAsync()
    {
        var layouts = await appStorageService.GetItemAsync<List<DashboardLayoutDetail>>(
            AppConstants.SessionStorageKeys.DashboardLayoutConfigsKey) ?? [];

        Layouts = [.. layouts];
    }

    private async Task LoadLayoutsFromApiAsync()
    {
        //Load Terminal 
        await FetchCurrentTerminalInfo();

        //Load Screen Layouts
        var response = await TerminalData.DataApi.ScreenLayoutSearchDetail<ScreenLayoutListModel>(
            new ScreenLayoutSearchRequest());

        var layouts = response.Data ?? [];

        Layouts = layouts.Select(l => new DashboardLayoutDetail(l)).ToList();

        await appStorageService.SetItemAsync(
            AppConstants.SessionStorageKeys.DashboardLayoutConfigsKey,
            TerminalLayouts);

        await LoadSelectedLayoutId();
        await EnsureDefaultSelectedLayoutAsync();
    }

    /// <summary>
    /// Loads the selected layout ID from session storage.
    /// </summary>
    private async Task LoadSelectedLayoutId()
    {
        SelectedLayoutId =
            await appStorageService.GetItemAsync<string>(AppConstants.SessionStorageKeys.DashboardLayoutId) ??
            string.Empty;
    }

    private async Task EnsureDefaultSelectedLayoutAsync()
    {
        if (string.IsNullOrEmpty(SelectedLayoutId))
        {
            var defaultLayoutId = TerminalData.DataApi.StoreUser.Terminal.DefaultScreenLayoutId;
            SelectedLayoutId = TerminalLayouts.FirstOrDefault(layout => layout.ScreenLayoutId == defaultLayoutId)?.ScreenLayoutId ??
                               string.Empty;

            await appStorageService.SetItemAsync(
                AppConstants.SessionStorageKeys.DashboardLayoutId,
                SelectedLayoutId);
        }
    }
    
    /// <summary>
    /// Executes an async action while showing a loading indicator.
    /// Ensures the loading state is properly cleared after completion.
    /// </summary>
    /// <param name="action">The async action to execute.</param>
    private async Task IsBusyFor(Func<Task> action)
    {
        try
        {
            IsRefreshing = true;
            await action();
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task FetchCurrentTerminalInfo()
    {
        if (!string.IsNullOrWhiteSpace(TerminalData.DataApi.StoreUser.Terminal.TerminalId))
        {
            Terminal = TerminalData.DataApi.StoreUser.Terminal;
            return;
        }

        try
        {
            var responseWrapper = await TerminalData.DataApi.TerminalGet(new() { TerminalId = TerminalData.LocalTerminalConfig.TerminalId });

            if (responseWrapper.IsSuccess && responseWrapper.Data != null)
            {
                Terminal = responseWrapper.Data;
            }
        }
        catch (Exception ex)
        {
            // Log any exceptions that occur during uniqueness check
            Console.WriteLine($"Error while fetching the terminal for home page: {ex.Message}");
        }
    }

    public void Clear()
    {
        Layouts.Clear();
        SelectedLayoutId = string.Empty;
        IsInitialized = false;
    }
}