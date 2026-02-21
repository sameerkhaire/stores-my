using Common.Utility.Models.Inventory;
using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Item;
using StoreInterface.Models.Role;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;
using System.Text;

namespace StoreUI.Pages.Pages.Settings.UserRole
{
    public partial class UserRoleListing : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }

        private int CurrentPage = 1;
        private int RowsPerPage = 10;
        private int NumberOfPages;

        private string SearchText = string.Empty;
        private bool IsShowLoader = true;
        private List<RoleModel> RoleItemSource = new();

        // Custom selection state (by RoleId) so we can control header tri-state
        private readonly HashSet<string> SelectedIds = new(StringComparer.Ordinal);
        private List<RoleModel> SelectedItemsFromTable = new();

        private BulkOperationResultHandler<RoleModel> _bulkOperationResultHandler = new();

        [Inject] private NavigationManager Nav { get; set; } = default!;
        [Inject] private RoleEditCreateState EditState { get; set; } = default!;

        private string LocalTenantId => TerminalData.LocalTerminalConfig.TenantId ?? string.Empty;

        /// <summary>
        /// Lifecycle hook invoked after authentication is validated.
        /// Sets the page title and loads the initial roles list.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
                MainLayout.AppBarTitle = Strings.Inventory;

            await GetRolesList(0);
        }

        /// <summary>
        /// Retrieves a page of roles from the API and updates pagination and selection state.
        /// </summary>
        /// <param name="page">1-based page index to load.</param>
        private async Task GetRolesList(int page)
        {
            try
            {
                if (IsShowLoader) SetLoading();

                page = Math.Max(0, (page - 1) * RowsPerPage);
                var responseWrapper = await TerminalData.DataApi.RoleGet(new RoleSearchRequest()
                {
                    Offset = page,
                    ReturnCount = true,
                    Limit = RowsPerPage,
                    Order = 1,
                    IncludeInactive = true,
                    SearchBy = SearchText,
                    IncludeGlobal = true
                }, true);

                if (responseWrapper.IsSuccess)
                {
                    RoleItemSource.Clear();
                    NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)responseWrapper.TotalCount / RowsPerPage));
                    if (responseWrapper.Data?.Any() == true)
                    {
                        RoleItemSource = responseWrapper.Data;
                        SyncSelectedItemsList();
                        await InvokeAsync(StateHasChanged);
                    }
                }
                else
                {
                    await ShowDialog(Strings.Error, responseWrapper.Error.Errors.First().Message, Buttons.Ok);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                if (IsShowLoader) SetLoading(false);
            }
        }

        /// <summary>
        /// Gets a flag consumed by the SearchField to inverse the page-level loading spinner.
        /// </summary>
        public bool GetIsShowLoader() => !IsShowLoader;

        /// <summary>
        /// Handles search text changes: resets paging and reloads data.
        /// </summary>
        /// <param name="searchText">The new search term.</param>
        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                await GetRolesList(CurrentPage);
            }
            catch { }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Navigates the browser history back one page.
        /// </summary>
        public async void OnBackClick() => await JSRuntime.InvokeVoidAsync("history.back");

        /// <summary>
        /// Enumerates rows that belong to the current tenant (eligible for selection).
        /// </summary>
        private IEnumerable<RoleModel> EligibleRows()
            => RoleItemSource.Where(r => r.TenantId == LocalTenantId);

        private int EligibleCount => EligibleRows().Count();
        private int EligibleSelectedCount => EligibleRows().Count(r => SelectedIds.Contains(r.RoleId));

        /// <summary>
        /// Computes tri-state value for the header checkbox based on eligible rows.
        /// </summary>
        private bool? HeaderTriState
            => EligibleCount == 0 ? false
               : EligibleSelectedCount == 0 ? false
               : EligibleSelectedCount == EligibleCount ? true
               : (bool?)null;

        /// <summary>
        /// Toggles selection for all eligible rows (those in the same tenant).
        /// </summary>
        /// <param name="val">
        /// When <c>false</c>, clears selection; for <c>true</c> and <c>null</c>, selects all.
        /// </param>
        private void ToggleAllEligible(bool? val)
        {
            bool selectAll = val != false;
            if (selectAll)
            {
                foreach (var r in EligibleRows())
                    SelectedIds.Add(r.RoleId);
            }
            else
            {
                foreach (var r in EligibleRows())
                    SelectedIds.Remove(r.RoleId);
            }

            SyncSelectedItemsList();
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Toggles selection for a single row, guarding against cross-tenant selection.
        /// </summary>
        /// <param name="row">The role row to toggle.</param>
        /// <param name="isChecked">Whether the row should be selected.</param>
        private void ToggleRowSelection(RoleModel row, bool isChecked)
        {
            if (row.TenantId != LocalTenantId) return;

            if (isChecked) SelectedIds.Add(row.RoleId);
            else SelectedIds.Remove(row.RoleId);

            SyncSelectedItemsList();
        }

        /// <summary>
        /// Synchronizes the concrete selected items list with the ID-based selection set.
        /// </summary>
        private void SyncSelectedItemsList()
        {
            SelectedItemsFromTable = RoleItemSource.Where(r => SelectedIds.Contains(r.RoleId)
                                                           && r.TenantId == LocalTenantId).ToList();
        }

        /// <summary>
        /// Determines whether the current selection contains any items matching the given active state.
        /// </summary>
        /// <param name="IsSelectedItemAreActive">
        /// <c>true</c> to check if there is any active item (enables Deactivate); 
        /// <c>false</c> to check for any inactive item (enables Activate).
        /// </param>
        private bool CheckForActiveOrInactiveItem(bool IsSelectedItemAreActive)
            => SelectedItemsFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null;

        /// <summary>
        /// Bulk-activates the selected roles.
        /// </summary>
        private async void OnClickOfActivateSelected() => await BulkActivateOrDeactivate(true);

        /// <summary>
        /// Bulk-deactivates the selected roles.
        /// </summary>
        private async void OnClickOfDeactivateSelected() => await BulkActivateOrDeactivate(false);

        /// <summary>
        /// Performs the bulk activation/deactivation operation and reports the result.
        /// </summary>
        /// <param name="status">Target active status to apply.</param>
        private async Task BulkActivateOrDeactivate(bool status)
        {
            SetLoading();
            await InvokeAsync(StateHasChanged);
            _bulkOperationResultHandler.Results.Clear();

            var itemsToUpdate = SelectedItemsFromTable.Where(item => item.Active != status).ToList();

            foreach (var item in itemsToUpdate)
            {
                var updateResult = await TerminalData.DataApi.RoleUpdate(new RoleCreateUpdateRequest()
                {
                    RoleId = item.RoleId,
                    Active = status,
                    Name = item.Name,
                    Description = item.Description,
                    Permissions = item.Permissions
                });

                _bulkOperationResultHandler.Results.Add(new BulkOperationModel<RoleModel>()
                {
                    Item = item,
                    IsSuccess = updateResult.IsSuccess,
                    ErrorMessage = updateResult.IsSuccess ? string.Empty : updateResult.Error.Message,
                    IsDefault = false
                });

                if (updateResult.IsSuccess)
                    item.Active = status;
            }

            SetLoading(false);
            await InvokeAsync(StateHasChanged);

            HandleBulkOperationResult(_bulkOperationResultHandler, status ? "activated" : "deactivated");
            ResetSelectionOfItems();
        }

        /// <summary>
        /// Shows a summary dialog for a bulk operation’s results.
        /// </summary>
        /// <param name="bulkOperationResult">Aggregated results for each item.</param>
        /// <param name="operation">Operation verb used in the message (e.g., "activated").</param>
        private async void HandleBulkOperationResult(BulkOperationResultHandler<RoleModel> bulkOperationResult, string operation)
        {
            var successList = bulkOperationResult.GetSuccessfulItems();
            var failedList = bulkOperationResult.GetFailedItems();
            var defaultList = bulkOperationResult.GetDefaultItems();

            var filteredFailedList = failedList.Except(defaultList).ToList();

            int successCount = successList.Count();
            int failedCount = filteredFailedList.Count();
            int defaultCount = defaultList.Count();

            var sb = new StringBuilder();
            if (defaultCount > 0) sb.AppendLine($"Default role{(defaultCount > 1 ? "s" : "")} can't be {operation}.");
            if (successCount > 0) sb.AppendLine($"{successCount} role{(successCount > 1 ? "s" : "")} {operation} successfully.");
            if (failedCount > 0) sb.AppendLine($"{failedCount} role{(failedCount > 1 ? "s" : "")} not {operation}.");

            await ShowDialog(Strings.UpdateRole, sb.ToString().Trim(), Buttons.Ok);
            ResetSelectionOfItems();
        }

        /// <summary>
        /// Clears the selection state and refreshes the UI.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedIds.Clear();
            SelectedItemsFromTable = new();
            InvokeAsync(StateHasChanged);
        }

        // ------ Row actions / others ------

        /// <summary>
        /// Navigates to the Add Role screen (creating a fresh edit state).
        /// </summary>
        private async void OnClickOfAddRole()
        {
            EditState.SetForCreate();
            Nav.NavigateTo(Routes.UserRole.AddEditUserRole);
        }

        /// <summary>
        /// Navigates to the Add/Edit Role screen with the provided item prefilled.
        /// </summary>
        /// <param name="item">The role to edit or view.</param>
        private async void OnClickOfEditAction(RoleModel item)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.RoleId)) return;
            EditState.SetForEdit(item);
            Nav.NavigateTo(Routes.UserRole.AddEditUserRole);
        }

        /// <summary>
        /// Handles the Active switch toggle for a single row and persists the change.
        /// </summary>
        /// <param name="value">The new active state.</param>
        /// <param name="item">The role being updated.</param>
        private void OnSwitchChanged(bool value, RoleModel item)
        {
            item.Active = value;
            InvokeAsync(StateHasChanged);

            _ = Task.Run(async () =>
            {
                var updateResult = await TerminalData.DataApi.RoleUpdate(new RoleCreateUpdateRequest()
                {
                    Name = item.Name,
                    RoleId = item.RoleId,
                    Active = value,
                    Description = item.Description,
                    Permissions = item.Permissions
                });
                if (updateResult.IsSuccess)
                {
                    string message = value
                        ? string.Format(Strings.ItemActivated, 1, Strings.Role)
                        : string.Format(Strings.ItemDeactivated, 1, Strings.Role);

                    _ = ShowDialog(Strings.UpdateRole, message, Buttons.Ok);
                }
            });
        }

        /// <summary>
        /// Pagination change handler: loads the selected page.
        /// </summary>
        /// <param name="i">1-based page index selected in the paginator.</param>
        private async void PageChanged(int i)
        {
            try
            {
                SetLoading();
                CurrentPage = i;
                await GetRolesList(CurrentPage);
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
        /// Shows a simple OK dialog with a title and message.
        /// </summary>
        /// <param name="title">Dialog title.</param>
        /// <param name="message">Dialog body text.</param>
        /// <param name="buttonText">Label for the positive button.</param>
        private async Task ShowDialog(string title, string message, string buttonText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title },
                { dialog => dialog.PositiveBtnTxt, buttonText },
                { dialog => dialog.ContentText, message},
                { dialog => dialog.VariantData, Variant.Text}
            };
            await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }

        /// <summary>
        /// Returns a CSS class for a row based on tenant ownership.
        /// </summary>
        /// <param name="role">Row model.</param>
        /// <param name="rowIndex">Row index (unused).</param>
        /// <returns>"row-non-tenant" for non-tenant rows; otherwise empty string.</returns>
        private string GetRowClass(RoleModel role, int rowIndex)
            => role.TenantId != LocalTenantId ? "row-non-tenant" : string.Empty;
    }
}
