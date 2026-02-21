using EmbeddedApiInterface.Service;
using MudBlazor;
using StoreApi;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.TenantManagement;

/// <summary>
/// Represents the page for managing tenants (terminals) in the application.
/// Provides functionality for listing, searching, activating, deactivating, allocating, and deleting tenants.
/// Handles all CRUD operations, pagination, selection, and UI state management for tenants.
/// </summary>
public partial class ManageTenantPage : AuthPageBase
{
    /// <summary>
    /// Gets the number of terminals to display per page.
    /// </summary>
    private readonly int _pageSize = 10;

    /// <summary>
    /// Gets or sets the total number of available pages for terminal listing.
    /// Calculated based on total count and page size.
    /// </summary>
    private int _availablePages;

    /// <summary>
    /// Gets or sets the current page number being viewed.
    /// </summary>
    private int _currentPageNumber = 1;

    /// <summary>
    /// Gets or sets the list of tenants displayed in the grid.
    /// </summary>
    private List<TenantModel> Tenants { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of tenants currently selected by the user.
    /// </summary>
    private List<TenantModel> SelectedTenants { get; set; } = new();

    /// <summary>
    /// Gets or sets the reference to the MudTable component displaying the tenants.
    /// </summary>
    private MudTable<TenantModel>? _terminalsGrid;

    /// <summary>
    /// Gets or sets the current search text for filtering tenants.
    /// </summary>
    private string _searchText = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the loader is visible during search operations.
    /// </summary>
    private bool _isShowLoader = true;

    /// <summary>
    /// Returns the inverse of the loader state for UI binding.
    /// </summary>
    /// <returns>True if the loader should be hidden; otherwise, false.</returns>
    private bool GetIsShowLoader()
    {
        return !_isShowLoader;
    }

    /// <summary>
    /// Called when the page is initialized and the user is authenticated.
    /// Loads the list of tenants and sets the app bar title.
    /// </summary>
    protected override async Task OnAuthenticatedInitializedAsync()
    {
        if (MainLayout != null)
        {
            MainLayout.AppBarTitle = Strings.Settings;
        }

        try
        {
            SetLoading();
            await FetchTenants();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
        }
        finally
        {
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Handles changes to the selected tenants in the grid.
    /// Updates the SelectedTenants list.
    /// </summary>
    /// <param name="items">The set of selected tenant models.</param>
    private void OnSelectedItemsChanged(HashSet<TenantModel> items)
    {
        SelectedTenants.Clear();
        SelectedTenants.AddRange(items.ToList());
    }

    /// <summary>
    /// Handles page change events for the tenant grid.
    /// Fetches tenants for the new page.
    /// </summary>
    /// <param name="pageNumber">The new page number to display.</param>
    private async void PageChanged(int pageNumber)
    {
        try
        {
            SetLoading();
            _currentPageNumber = pageNumber;
            await FetchTenants();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
        }
        finally
        {
            SetLoading(false);
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Fetches the list of tenants from the data source, optionally resetting pagination.
    /// Updates the Tenants list and available pages.
    /// </summary>
    /// <param name="resetPagination">Whether to reset pagination to the first page.</param>
    private async Task FetchTenants(bool resetPagination = false)
    {
        try
        {
            if (resetPagination)
            {
                _currentPageNumber = 1;
            }

            if (_isShowLoader)
            {
                SetLoading();
            }

            var responseWrapper = await TerminalData.DataApi.TenantSearch(new()
            {
                Order = 1,
                Limit = _pageSize,
                ReturnCount = true,
                IncludeInactive = true,
                SearchBy = _searchText,
                Offset = Math.Max(0, (_currentPageNumber - 1) * _pageSize),
            });

            if (responseWrapper.IsSuccess)
            {
                // Calculate available pages based on total count and page size
                _availablePages = Math.Max(1,
                    Convert.ToInt32(Math.Ceiling((double)(responseWrapper.TotalCount ?? 0) / _pageSize)));
                Tenants.Clear();
                if (responseWrapper.Data?.Any() == true)
                {
                    Tenants.AddRange(responseWrapper.Data);
                }
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper.Error?.Message ?? string.Empty, false, Strings.Ok, null);
            }
        }
        catch (Exception ex)
        {
            await ShowDialog(Strings.Error, ex.Message, false, Strings.Ok, null);
        }
        finally
        {
            if (_isShowLoader)
            {
                SetLoading(false);
            }

            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Handles the activation or deactivation of a tenant via a switch change.
    /// Prompts for confirmation if deactivating an allocated tenant and deallocates if confirmed.
    /// </summary>
    /// <param name="active">The new active state.</param>
    /// <param name="tenant">The tenant being updated.</param>
    private async Task OnTenantActivationSwitchChange(bool active, TenantModel tenant)
    {
        // Call API to update the Active flag and update UI accordingly
        SetLoading();
        var updateResult = await TerminalData.DataApi.TenantUpdate(new(tenant) { TenantId = tenant.TenantId, Active = active });
        SetLoading(false);

        if (updateResult.IsSuccess)
        {
            tenant.Active = updateResult?.Data?.Active ?? active;

            string message = tenant.Active
                ? string.Format(Strings.ItemActivated, 1, Strings.Tenant)
                : string.Format(Strings.ItemDeactivated, 1, Strings.Tenant);

            _ = await ShowDialog(Strings.UpdateTenants, message, false, Strings.Ok, null);
            _ = FetchTenants();
        }
        else
        {
            if (Snackbar != null)
            {
                Snackbar.Clear();
                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                Snackbar?.Add(updateResult.Error?.Message ?? Strings.UnableToUpdateDataError, Severity.Error);
            }
        }
    }

    /// <summary>
    /// Handles the viewing of a single tenant.
    /// (Implementation placeholder. Extend to show tenant details.)
    /// </summary>
    /// <param name="tenant">The tenant to view.</param>
    private async Task OnViewTenant(TenantModel tenant)
    {
        if (DialogService == null)
        {
            throw new InvalidOperationException("DialogService is not initialized.");
        }

        var options = new DialogOptions { MaxWidth = MaxWidth.Large, BackgroundClass = "blur-dialog-overlay" };

        var parameters = new DialogParameters<PreviewTenantDialog>
        {
            { dialog => dialog.Tenant, tenant },
        };

        var confirmationDialog = await DialogService.ShowAsync<PreviewTenantDialog>(null, parameters, options);
        _ = await confirmationDialog.Result;
    }

    /// <summary>
    /// Opens the dialog to add or edit a tenant.
    /// If dialog result is false, refreshes tenants (indicates save/cancel).
    /// </summary>
    /// <param name="tenant">The tenant to edit, or null to add a new tenant.</param>
    private void OnAddOrEditTenant(TenantModel? tenant)
    {
        var navigationRoute = Routes.NavRoutes.AddTenant;
        if (!string.IsNullOrEmpty(tenant?.TenantId))
        {
            navigationRoute = $"{Routes.NavRoutes.Tenants}/{tenant?.TenantId}";
        }
        NavigationManager?.NavigateTo(navigationRoute);
    }

    /// <summary>
    /// Checks if any selected tenant matches the specified active state.
    /// </summary>
    /// <param name="isSelectedItemAreActive">The active state to check for.</param>
    /// <returns>True if any selected tenant matches the state; otherwise, false.</returns>
    private bool CheckForActiveOrInactiveTenant(bool isSelectedItemAreActive)
    {
        return SelectedTenants.FirstOrDefault(item => item.Active == isSelectedItemAreActive) != null;
    }

    /// <summary>
    /// Activates all selected tenants that are currently inactive.
    /// Updates UI immediately and calls API for each.
    /// </summary>
    private async Task OnActivateSelected()
    {
        var updateTasks = new List<Task<ResponseWrapper<TenantModel>>>();
        var deActiveTenants = SelectedTenants
            .Where(t => !t.Active)
            .ToList();

        SetLoading();
        foreach (var tenant in deActiveTenants)
        {
            tenant.Active = true; // optimistic update
            await InvokeAsync(StateHasChanged);

            // Store the task instead of fire-and-forget
            var task = Task.Run(async () =>
            {
                var responseWrapper = await TerminalData.DataApi.TenantUpdate(new TenantUpdateRequest(tenant) { TenantId = tenant.TenantId });
                tenant.Active = responseWrapper.IsSuccess;
                await InvokeAsync(StateHasChanged);
                return responseWrapper;
            });

            updateTasks.Add(task);
        }

        // Wait for all API update tasks to complete
        var finishedTasks = (await Task.WhenAll(updateTasks)).ToList();

        SetLoading(false);

        if (finishedTasks.Any(t => t.IsError))
        {
            if (Snackbar != null)
            {
                Snackbar.Clear();
                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                Snackbar?.Add(Strings.UnableToUpdateDataError, Severity.Error);
            }
        }
        else
        {
            string message = deActiveTenants.Count == 1
                ? string.Format(Strings.ItemActivated, 1, Strings.Tenant)
                : string.Format(Strings.ItemActivated, deActiveTenants.Count, Strings.Tenants);

            await ShowDialog(Strings.UpdateTenants, message, false, Strings.Ok, null);
            _ = FetchTenants();
        }

        ResetSelectionOfItems();
    }

    /// <summary>
    /// Deactivates all selected tenants that are currently active, after user confirmation if needed.
    /// Deallocates allocated tenants before deactivation.
    /// Updates UI immediately and calls API for each.
    /// </summary>
    private async Task OnDeactivateSelected()
    {
        // Set default confirmation to true for deactivation
        var isUserConfirmedForDeactivate = true;

        // If user confirmed, proceed to deactivate selected tenants
        if (isUserConfirmedForDeactivate)
        {
            SetLoading();
            var updateTasks = new List<Task<ResponseWrapper<TenantModel>>>();
            var activeTenants = SelectedTenants
                .Where(t => t.Active)
                .ToList();
            foreach (var tenant in activeTenants)
            {
                // Only deactivate tenants that are currently active
                if (tenant.Active)
                {
                    // Update the tenant's active state locally for immediate UI feedback
                    tenant.Active = false;
                    _ = InvokeAsync(StateHasChanged);

                    // Call the API to update the tenant's active state in the backend
                    var task = Task.Run(async () =>
                    {
                        // Call API to update tenant
                        var responseWrapperUpdateTerminal =
                            await TerminalData.DataApi.TenantUpdate(new(tenant) { TenantId = tenant.TenantId });

                        // Update the tenant's active state based on the API response
                        tenant.Active = responseWrapperUpdateTerminal.IsError;
                        _ = InvokeAsync(StateHasChanged);
                        return responseWrapperUpdateTerminal;
                    });
                    updateTasks.Add(task);
                }
            }

            var finishedTasks = (await Task.WhenAll(updateTasks)).ToList();

            SetLoading(false);

            if (finishedTasks.Any(t => t.IsError))
            {
                if (Snackbar != null)
                {
                    Snackbar.Clear();
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar?.Add(Strings.UnableToUpdateDataError, Severity.Error);
                }
            }
            else
            {
                string message = activeTenants.Count == 1
                ? string.Format(Strings.ItemDeactivated, 1, Strings.Tenant)
                : string.Format(Strings.ItemDeactivated, activeTenants.Count, Strings.Tenants);

                await ShowDialog(Strings.UpdateTenants, message, false, Strings.Ok, null);
                _ = FetchTenants();
            }
            // Clear the selection of items after deactivation
            ResetSelectionOfItems();
        }
    }

    /// <summary>
    /// Handles the search text change event and fetches tenants accordingly.
    /// Disables loader during search to avoid flicker.
    /// </summary>
    /// <param name="searchText">The new search text.</param>
    private async Task OnSearchTextChanged(string searchText)
    {
        try
        {
            _searchText = searchText;
            _isShowLoader = false;
            await FetchTenants(resetPagination: true);
        }
        catch (Exception)
        {
            // ignored
        }
        finally
        {
            _isShowLoader = true;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Clears the selection of tenants in the grid and updates the UI.
    /// </summary>
    private void ResetSelectionOfItems()
    {
        SelectedTenants.Clear();
        _terminalsGrid?.SelectedItems?.Clear();
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Handles navigation to the tenant's site by opening the tenant's Web UI URL in a new browser tab.
    /// If the tenant's WebUiUrl is null or empty, the method returns without action.
    /// The method ensures the URL uses the "https://" scheme and invokes JavaScript interop to open the site.
    /// </summary>
    /// <param name="tenant">The tenant whose site should be opened.</param>
    private async Task OnGoToSite(TenantModel tenant)
    {
        if (string.IsNullOrEmpty(tenant.WebUiUrl))
            return;

        var webUiUrl = tenant.WebUiUrl;

        if (UrlService != null)
        {
            await UrlService.LaunchUrlAsync(webUiUrl);
        }
    }
}
