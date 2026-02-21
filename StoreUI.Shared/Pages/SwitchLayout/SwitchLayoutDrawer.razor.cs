using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreUI.Pages.Interfaces;

namespace StoreUI.Pages.Pages.SwitchLayout;

public partial class SwitchLayoutDrawer : ComponentBase, IDisposable
{
    #region Properties

    [Inject] private ISwitchLayoutService? SwitchLayoutService { get; set; }

    [Inject] private NavigationManager? NavigationManager { get; set; }

    [Parameter] public bool AutoNavigateToDashboard { get; set; } = true;

    private bool _isLoading;

    /// <summary>
    /// Indicates whether the page is currently loading data or performing operations.
    /// Setting this value triggers a Loader into UI.
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            _isLoading = value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    private bool IsOpen
    {
        get => SwitchLayoutService?.Open ?? false;
        set
        {
            if (SwitchLayoutService != null)
            {
                SwitchLayoutService.Open = value;
            }
        }
    }

    private string SelectedLayoutName => SelectedLayout?.Name ?? string.Empty;

    private List<DashboardLayoutDetail> Layouts => SwitchLayoutService?.TerminalLayouts ?? [];

    private DashboardLayoutDetail? SelectedLayout =>
        Layouts.FirstOrDefault(d => d.ScreenLayoutId == SwitchLayoutService?.SelectedLayoutId) ??
        Layouts.FirstOrDefault();

    #endregion

    protected override void OnInitialized()
    {
        base.OnInitialized();
        if (SwitchLayoutService != null)
        {
            SwitchLayoutService.OnOpenChanged += OnOpenChanged;
            SwitchLayoutService.OnRefreshStateChanged += OnSwitchLayoutRefreshing;
        }
    }

    private Task OnSwitchLayoutRefreshing()
    {
        IsLoading = SwitchLayoutService?.IsRefreshing ?? false;
        return Task.CompletedTask;
    }

    private async Task OnOpenChanged()
    {
        await InvokeAsync(StateHasChanged);
    }

    private void OnClose()
    {
        if (SwitchLayoutService != null)
        {
            SwitchLayoutService.Open = false;
        }
    }

    private async Task OnSelectLayout(DashboardLayoutDetail item)
    {
        if (SwitchLayoutService != null)
        {
            await SwitchLayoutService.UpdateSelectedLayoutAsync(item.ScreenLayoutId);
            SwitchLayoutService.Open = false;

            if (NavigationManager != null && AutoNavigateToDashboard) 
                NavigateToDashboard();
            
            await InvokeAsync(StateHasChanged);
        }
    }

    private void NavigateToDashboard()
    {
        if (NavigationManager == null || !AutoNavigateToDashboard)
            return;

        if (!NavigationManager.ToBaseRelativePath(NavigationManager.Uri)
                .Equals("home", StringComparison.OrdinalIgnoreCase))
        {
            NavigationManager?.NavigateTo("/home", false, true);
        }
    }
    
    public void Dispose()
    {
        if (SwitchLayoutService != null)
        {
            SwitchLayoutService.OnOpenChanged -= OnOpenChanged;
            SwitchLayoutService.OnRefreshStateChanged -= OnSwitchLayoutRefreshing;
        }
    }
}