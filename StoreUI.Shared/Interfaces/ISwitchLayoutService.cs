using Common.Utility.Models.ScreenLayoutModels;

namespace StoreUI.Pages.Interfaces;

/// <summary>
/// Provides methods and properties for switching and managing terminal layouts.
/// </summary>
public interface ISwitchLayoutService
{
    /// <summary>
    /// Gets or sets a value indicating whether the layout switcher is open.
    /// </summary>
    bool Open { get; set; }

    /// <summary>
    /// Gets a value indicating whether the service has been initialized.
    /// </summary>
    bool IsInitialized { get; }

    /// <summary>
    /// Occurs when the <see cref="Open"/> state changes.
    /// </summary>
    event Func<Task>? OnOpenChanged;
    
    /// <summary>
    /// Toggles the <see cref="Open"/> state.
    /// </summary>
    void ToggleOpen();
    
    /// <summary>
    /// Gets the list of available terminal specific layouts.
    /// </summary>
    List<DashboardLayoutDetail> TerminalLayouts { get; }

    /// <summary>
    /// Gets the currently selected dashboard layout ID.
    /// </summary>
    string SelectedLayoutId { get; }
    
    /// <summary>
    /// Occurs when the <see cref="SelectedLayoutId"/> changes.
    /// </summary>
    event Func<Task>? OnSelectedLayoutChanged;

    /// <summary>
    /// Gets a value indicating whether the layout data is currently refreshing.
    /// </summary>
    bool IsRefreshing { get; }
    
    /// <summary>
    /// Occurs when the <see cref="IsRefreshing"/> state changes.
    /// </summary>
    event Func<Task>? OnRefreshStateChanged;

    /// <summary>
    /// Updates the selected layout asynchronously.
    /// </summary>
    /// <param name="layoutId">The ID of the layout to select.</param>
    Task UpdateSelectedLayoutAsync(string layoutId);

    /// <summary>
    /// Initializes the layout service asynchronously.
    /// </summary>
    /// <param name="force">Force to load dashboard layouts from the api.</param>
    Task InitialiseAsync(bool force = false);

    /// <summary>
    /// Refreshes the latest layout data asynchronously from the api.
    /// </summary>
    Task RefreshAsync();

    /// <summary>
    /// Clears the layout service state.
    /// </summary>
    void Clear();
}