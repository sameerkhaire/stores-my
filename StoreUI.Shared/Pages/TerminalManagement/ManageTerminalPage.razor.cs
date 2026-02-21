using EmbeddedApiInterface.Service;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Terminal;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.TerminalManagement;

/// <summary>
/// Page for managing terminals, including listing, activation, deactivation, allocation, and deletion.
/// Handles all terminal CRUD operations, search, pagination, and selection logic.
/// </summary>
public partial class ManageTerminalPage : AuthPageBase
{
    /// <summary>
    /// Number of terminals to display per page.
    /// </summary>
    private readonly int _pageSize = 10;

    /// <summary>
    /// Total number of available pages for terminal listing.
    /// Calculated based on total count and page size.
    /// </summary>
    private int _availablePages;

    /// <summary>
    /// The current page number being viewed.
    /// </summary>
    private int _currentPageNumber = 1;

    /// <summary>
    /// List of terminals displayed in the grid.
    /// </summary>
    private List<TerminalModel> Terminals { get; set; } = new();

    /// <summary>
    /// List of terminals currently selected by the user.
    /// </summary>
    private List<TerminalModel> SelectedTerminals { get; set; } = new();

    /// <summary>
    /// Reference to the MudTable component displaying the terminals.
    /// </summary>
    private MudTable<TerminalModel>? _terminalsGrid;

    /// <summary>
    /// The current search text for filtering terminals.
    /// </summary>
    private string _searchText = string.Empty;

    /// <summary>
    /// Manages the loader visibility during search operations.
    /// </summary>
    private bool _isShowLoader = true;

    /// <summary>
    /// Returns the inverse of the loader state for UI binding.
    /// </summary>
    private bool GetIsShowLoader()
    {
        return !_isShowLoader;
    }

    /// <summary>
    /// Called when the page is initialized and the user is authenticated.
    /// Loads the list of terminals and sets the app bar title.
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
            await FetchTerminals();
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
    /// Handles changes to the selected terminals in the grid.
    /// Updates the SelectedTerminals list.
    /// </summary>
    /// <param name="items">The set of selected terminal models.</param>
    private void OnSelectedItemsChanged(HashSet<TerminalModel> items)
    {
        SelectedTerminals.Clear();
        SelectedTerminals.AddRange(items.ToList());
    }

    /// <summary>
    /// Handles page change events for the terminal grid.
    /// Fetches terminals for the new page.
    /// </summary>
    /// <param name="pageNumber">The new page number to display.</param>
    private async void PageChanged(int pageNumber)
    {
        try
        {
            SetLoading();
            _currentPageNumber = pageNumber;
            await FetchTerminals();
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
    /// Fetches the list of terminals from the data source, optionally resetting pagination.
    /// Updates the Terminals list and available pages.
    /// </summary>
    /// <param name="resetPagination">Whether to reset pagination to the first page.</param>
    private async Task FetchTerminals(bool resetPagination = false)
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

            var responseWrapper = await TerminalData.DataApi.TerminalSearch(new()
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
                Terminals.Clear();
                if (responseWrapper.Data?.Any() == true)
                {
                    Terminals.AddRange(responseWrapper.Data);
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
    /// Handles the activation or deactivation of a terminal via a switch change.
    /// Prompts for confirmation if deactivating an allocated terminal and deallocates if confirmed.
    /// </summary>
    /// <param name="active">The new active state.</param>
    /// <param name="terminal">The terminal being updated.</param>
    private async Task OnTerminalActivationSwitchChange(bool active, TerminalModel terminal)
    {
        bool isUserConfirmedForDeactivate = false;
        // If terminal is allocated and being deactivated, confirm with user
        if (terminal.TerminalAllocated && !active)
        {
            isUserConfirmedForDeactivate = await ShowDialog
            (
                string.Format(Strings.DeactivateDailogTitle, Strings.Terminal),
                Strings.DeactivateTerminalMessage,
                true,
                Strings.YesText,
                Strings.NoText
            );

            // If a user confirms their action, then deallocate the terminal first
            if (isUserConfirmedForDeactivate)
            {
                var responseWrapper = await IsBusyFor(() => TerminalData.DataApi
                .TerminalDeallocate(new() { TerminalId = terminal.TerminalId }));
            }
        }

        // Proceed if not allocated, activating, or user confirmed deactivation
        if (!terminal.TerminalAllocated || active || isUserConfirmedForDeactivate)
        {
            // Call API to update the Active flag and update UI accordingly
            var updateResult = await IsBusyFor(() => TerminalData.DataApi
            .TerminalUpdate(new(terminal) { Active = active }));

            if (updateResult?.IsSuccess == true)
            {
                terminal.Active = updateResult?.Data?.Active ?? active;

                string message = terminal.Active
                    ? string.Format(Strings.ItemActivated, 1, Strings.Terminal)
                    : string.Format(Strings.ItemDeactivated, 1, Strings.Terminal);

                _ = await ShowDialog(Strings.UpdateTerminal, message, false, Strings.Ok, null);
                _ = FetchTerminals();
            }
        }
    }

    /// <summary>
    /// Handles the deletion of a single terminal after user confirmation.
    /// Deallocates if needed before deleting.
    /// </summary>
    /// <param name="terminal">The terminal to delete.</param>
    private async Task OnDeleteTerminal(TerminalModel terminal)
    {
        bool isUserConfirmedForDelete = await ShowDialog
        (
            string.Format(Strings.DeleteDialogTitle, Strings.Terminal),
            Strings.DeleteTerminalMessage,
            true,
            Strings.YesText,
            Strings.NoText
        );

        if (isUserConfirmedForDelete)
        {
            if (terminal.TerminalAllocated)
            {
                // Deallocate the terminal before deleting the terminal
                var responseWrapper = await TerminalData.DataApi.TerminalDeallocate(new TerminalDeallocateRequest
                {
                    TerminalId = terminal.TerminalId
                });

                if (responseWrapper.IsSuccess)
                {
                    SetLoading();
                    await DeleteTerminal([terminal]);
                    SetLoading(false);
                }
            }
            else
            {
                SetLoading();
                await DeleteTerminal([terminal]);
                SetLoading(false);
            }
        }

        await InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Opens the dialog to add or edit a terminal.
    /// If dialog result is false, refreshes terminals (indicates save/cancel).
    /// </summary>
    /// <param name="terminal">The terminal to edit, or null to add a new terminal.</param>
    private void OnAddOrEditTerminal(TerminalModel? terminal)
    {
        if (terminal != null)
        {
            NavigateTo(
                Routes.Terminal.EditTerminals.Replace("{terminalId}", terminal.TerminalId)
            );
            return;
        }
        
        NavigateTo(Routes.Terminal.AddTerminals);
    }

    /// <summary>
    /// Checks if any selected terminal matches the specified active state.
    /// </summary>
    /// <param name="isSelectedItemAreActive">The active state to check for.</param>
    /// <returns>True if any selected terminal matches the state; otherwise, false.</returns>
    private bool CheckForActiveOrInactiveTerminal(bool isSelectedItemAreActive)
    {
        return SelectedTerminals.FirstOrDefault(item => item.Active == isSelectedItemAreActive) != null;
    }

    /// <summary>
    /// Activates all selected terminals that are currently inactive.
    /// Updates UI immediately and calls API for each.
    /// </summary>
    private async Task OnActivateSelected()
    {
        var updateTasks = new List<Task>();
        var deActiveTerminals = SelectedTerminals
            .Where(t => !t.Active)
            .ToList();

        SetLoading();
        foreach (var terminal in deActiveTerminals)
        {
            terminal.Active = true; // optimistic update
            await InvokeAsync(StateHasChanged);

            // Store the task instead of fire-and-forget
            var task = Task.Run(async () =>
            {
                var responseWrapper = await TerminalData.DataApi.TerminalUpdate(new(terminal));
                terminal.Active = responseWrapper.IsSuccess;
                await InvokeAsync(StateHasChanged);
            });

            updateTasks.Add(task);
        }

        // Wait for all API update tasks to complete
        await Task.WhenAll(updateTasks);

        SetLoading(false);

        string message = deActiveTerminals.Count == 1
            ? string.Format(Strings.ItemActivated, 1, Strings.Terminal)
            : string.Format(Strings.ItemActivated, deActiveTerminals.Count, Strings.Terminals);

        await ShowDialog(Strings.UpdateTerminal, message, false, Strings.Ok, null);
        _ = FetchTerminals();

        ResetSelectionOfItems();
    }

    /// <summary>
    /// Deactivates all selected terminals that are currently active, after user confirmation if needed.
    /// Deallocates allocated terminals before deactivation.
    /// Updates UI immediately and calls API for each.
    /// </summary>
    private async Task OnDeactivateSelected()
    {
        // Set default confirmation to true for deactivation
        var isUserConfirmedForDeactivate = true;

        // If any selected terminal is allocated, prompt the user for confirmation before deactivation
        var allocatedTerminals = SelectedTerminals.Where(terminal => terminal.TerminalAllocated);
        if (allocatedTerminals.Any())
        {
            isUserConfirmedForDeactivate = await ShowDialog
            (
                string.Format(Strings.DeactivateDailogTitle,
                    SelectedTerminals.Count > 1 ? Strings.Terminals : Strings.Terminal),
                Strings.DeactivateTerminalMessage,
                true,
                Strings.YesText,
                Strings.NoText
            );
        }

        // If user confirmed, proceed to deactivate selected terminals
        if (isUserConfirmedForDeactivate)
        {
            SetLoading();
            var updateTasks = new List<Task>();
            var activeTerminals = SelectedTerminals
                .Where(t => t.Active)
                .ToList();
            foreach (var terminal in activeTerminals)
            {
                // Only deactivate terminals that are currently active
                if (terminal.Active)
                {
                    // Update the terminal's active state locally for immediate UI feedback
                    terminal.Active = false;
                    _ = InvokeAsync(StateHasChanged);

                    // Call the API to update the terminal's active state in the backend
                    var task = Task.Run(async () =>
                    {
                        if (terminal.TerminalAllocated)
                        {
                            // Call API to deallocate the terminal
                            var responseWrapperDeallocateTerminal =
                                await TerminalData.DataApi.TerminalDeallocate(
                                    new() { TerminalId = terminal.TerminalId });
                        }

                        // Call API to update terminal
                        var responseWrapperUpdateTerminal =
                            await TerminalData.DataApi.TerminalUpdate(new(terminal));

                        // Update the terminal's active state based on the API response
                        terminal.Active = responseWrapperUpdateTerminal.IsError;
                        _ = InvokeAsync(StateHasChanged);
                    });
                    updateTasks.Add(task);
                }
            }

            await Task.WhenAll(updateTasks);

            string message = activeTerminals.Count == 1
                ? string.Format(Strings.ItemDeactivated, 1, Strings.Terminal)
                : string.Format(Strings.ItemDeactivated, activeTerminals.Count, Strings.Terminals);

            await ShowDialog(Strings.UpdateTerminal, message, false, Strings.Ok, null);
            _ = FetchTerminals();
            // Clear the selection of items after deactivation
            ResetSelectionOfItems();
        }
        SetLoading(false);
    }

    /// <summary>
    /// Deletes all selected terminals after user confirmation.
    /// Removes from a local list and refreshes if successful.
    /// </summary>
    private async Task OnDeleteSelected()
    {
        // Determine if only one terminal is selected for deletion
        bool isDeletingSingleUser = SelectedTerminals.Count == 1;

        // Show confirmation dialog to the user before deleting terminals
        bool isUserConfirmedForDelete = await ShowDialog
        (
            string.Format(Strings.DeleteDialogTitle, isDeletingSingleUser ? Strings.Terminal : Strings.Terminals),
            Strings.DeleteTerminalMessage,
            true,
            Strings.YesText,
            Strings.NoText
        );

        if (isUserConfirmedForDelete)
        {
            SetLoading(); // Set loading state while deleting
            await DeleteTerminal(SelectedTerminals);
            SetLoading(false); // Reset loading state
        }
    }

    /// <summary>
    /// Deletes the specified list of terminals by sending their Ids to the backend API. 
    /// Removes deleted terminals from the listing and shows appropriate error messages if needed.
    /// Handles deallocation for allocated terminals before deletion.
    /// </summary>
    /// <param name="terminalsToBeDeleted">The list of terminals to delete.</param>
    private async Task DeleteTerminal(List<TerminalModel> terminalsToBeDeleted)
    {
        if (terminalsToBeDeleted.Count == 0)
            return;

        var terminalIdsToBeDeleted = terminalsToBeDeleted
            .Select(item => item.TerminalId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet();

        try
        {
            foreach (var terminal in terminalsToBeDeleted)
            {
                if (terminal.TerminalAllocated)
                {
                    _ = await TerminalData.DataApi
                    .TerminalDeallocate(new TerminalDeallocateRequest { TerminalId = terminal.TerminalId });
                }
            }

            var deleteModel = new TerminalDeleteRequest { TerminalIds = terminalIdsToBeDeleted };

            var response = await TerminalData.DataApi.TerminalDelete(deleteModel);

            var errorMessage = response.Error?.Errors.FirstOrDefault()?.Message;
            string? message = null;
            if (response.IsSuccess)
            {
                Terminals.RemoveRange(terminalsToBeDeleted);
                if (!Terminals.Any() && _currentPageNumber > 1)
                {
                    _currentPageNumber--;
                }

                message = terminalsToBeDeleted.Count == 1
                    ? string.Format(Strings.ItemDeletedSuccessfully, terminalsToBeDeleted.Count, Strings.Terminal)
                    : string.Format(Strings.ItemsDeletedSuccessfully, terminalsToBeDeleted.Count, Strings.Terminals);

                await ShowDialog(Strings.DeleteTerminal, message, false, Strings.Ok, null);
                await FetchTerminals();
            }
            else
            {
                var inUseIds = terminalIdsToBeDeleted
                    .Where(id => !string.IsNullOrWhiteSpace(id) &&
                                 errorMessage?.IndexOf(id, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToHashSet();

                int inUseCount = inUseIds.Count;

                string inUseItemNames = string.Join(", ",
                    terminalsToBeDeleted
                        .Where(item =>
                            !string.IsNullOrWhiteSpace(item.TerminalId) && inUseIds.Contains(item.TerminalId))
                        .Select(item => item.Name));

                if (inUseCount > 0)
                {
                    string errorText = inUseCount == 1
                        ? string.Format(Strings.ItemInUseError, inUseItemNames, Strings.Is)
                        : string.Format(Strings.ItemsInUseError, inUseItemNames, Strings.Are);

                    if (message != null)
                    {
                        await ShowDialog(Strings.DeleteTerminal, $"{message}<br/>{errorText}", false, Strings.Ok, null);
                    }
                    else
                    {
                        await ShowDialog(Strings.DeleteTerminal, errorText, false, Strings.Ok, null);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(errorMessage))
                {
                    await ShowDialog(Strings.Error, errorMessage, false, Strings.Ok, null);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(@"DeleteItem Exception: " + ex.Message);
        }
    }

    /// <summary>
    /// Handles the search text change event and fetches terminals accordingly.
    /// Disables loader during search to avoid flicker.
    /// </summary>
    /// <param name="searchText">The new search text.</param>
    private async Task OnSearchTextChanged(string searchText)
    {
        try
        {
            _searchText = searchText;
            _isShowLoader = false;
            await FetchTerminals(resetPagination: true);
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
    /// Clears the selection of terminals in the grid and updates the UI.
    /// </summary>
    private void ResetSelectionOfItems()
    {
        SelectedTerminals.Clear();
        _terminalsGrid?.SelectedItems?.Clear();
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Opens the dialog to allocate a terminal.
    /// If allocation was successful, refreshes terminals.
    /// </summary>
    /// <param name="terminal">The terminal to allocate.</param>
    private async Task OnAllocateTerminal(TerminalModel? terminal)
    {
        var options = new DialogOptions()
        {
            NoHeader = true,
            FullWidth = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Medium,
            BackgroundClass = "blur-dialog-overlay"
        };

        var parameters = new DialogParameters<AllocateTerminalDialog>();

        if (terminal != null)
        {
            parameters.Add(dialog => dialog.Terminal, terminal);
        }

        // Ensure DialogService is not null before calling ShowAsync
        if (DialogService != null)
        {
            var allocateTerminalDialog =
                await DialogService.ShowAsync<AllocateTerminalDialog>(null, parameters, options);
            var result = await allocateTerminalDialog.Result;
            // If allocation was successful, refresh terminals
            if ((bool?)result?.Data == true)
            {
                _ = FetchTerminals();
            }
        }
    }

    /// <summary>
    /// Handles the deallocation of a terminal after user confirmation.
    /// Calls API and refreshes list if successful.
    /// </summary>
    /// <param name="terminal">The terminal to deallocate.</param>
    private async Task OnDeallocateTerminal(TerminalModel terminal)
    {
        bool isUserConfirmedForDeallocate = await ShowDialog
        (
            Strings.DeallocateTerminal,
            Strings.DeallocateTerminalMessage,
            true,
            Strings.YesText,
            Strings.NoText
        );

        if (isUserConfirmedForDeallocate)
        {
            var responseWrapper = await TerminalData.DataApi.TerminalDeallocate(new()
            {
                TerminalId = terminal.TerminalId,
            });

            if (responseWrapper.IsSuccess)
            {
                _ = FetchTerminals();
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper.Error?.Message ?? string.Empty, false, Strings.Ok, null);
            }
        }
    }
}
