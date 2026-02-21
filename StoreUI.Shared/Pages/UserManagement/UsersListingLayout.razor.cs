using EmbeddedApiInterface.Responses;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Role;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.UserManagement
{
    public partial class UsersListingLayout : AuthPageBase
    {
        [Inject] IJSRuntime JSRuntime { get; set; }
        [Inject] IDialogService DialogService { get; set; }

        /// <summary>
        /// this param is used to indicate the current page in the 
        /// page navigation.
        /// </summary>
        private int CurrentPage = 1;

        /// <summary>
        /// This param shows the number of rows present at one page.
        /// </summary>
        private int RowsPerPage = 10;

        /// <summary>
        /// This param shows the total number of pages are there where
        /// each page contains the 10 values in the page.
        /// </summary>
        private int NumberOfPages;

        /// <summary>
        /// This instance is used in the UI to unselect the item programatically as selection was
        /// persisting in the table.
        /// </summary>
        private MudTable<UserModel> UserGrid;

        /// <summary>
        /// This param contains the selected items listing from the table.
        /// 
        /// This item listing will be cleared upon delete or upon unselection of all items.
        /// </summary>
        private List<UserModel> SelectedItemsFromTable = new List<UserModel>();

        /// <summary>
        /// This param contains the listing of users.
        /// 
        /// The data in this list comes from the API of fetch all users.
        /// The list is rendered through the 10 item segregations i.e. per
        /// page.
        /// 
        /// Model used in the list is at the store APi and not at the utility.
        /// </summary>
        private List<UserModel> usersList = new List<UserModel>();
        public List<UserModel> UsersList
        {
            get => usersList;
            set => usersList = value;
        }

        /// <summary>
        /// This param contains the roles for the users.
        /// 
        /// This param is useful for sending the data in the add edit flow
        /// dialog. 
        /// 
        /// Data of this param is used to assign the user a role in add / edit flow.
        /// 
        /// Model used in the list is at the store APi and not at the utility.
        /// </summary>
        private List<RoleModel> roles = new List<RoleModel>();
        public List<RoleModel> Roles
        {
            get => roles;
            set => roles = value;
        }

        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;

        /// <summary>
        /// Called when the component is initialized.
        /// </summary>
        /// <returns></returns>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Settings;
            }
            try
            {
                SetLoading();
                await GetAllRoles();
                await GetUsersList(0);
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

        private async Task OnSearchTextChanged(string searchText)
        {
            try
            {
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                await GetUsersList(CurrentPage);
            }
            catch (Exception e) { }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method will be called when the component is initialized.
        /// 
        /// This method is responsible for fetching the list of roles
        /// assignable to the user.
        /// 
        /// This method fills the data in the [Roles] param when roles obtained 
        /// from the API.
        /// </summary>
        /// <returns></returns>
        private async Task GetAllRoles()
        {
            ResponseWrapper<List<RoleModel>> responseWrapper = await TerminalData.DataApi.RoleGet(new RoleSearchRequest()
            {
                IncludeGlobal = true,
                IncludeInactive = false,
                Limit = int.MaxValue,
            });

            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                if (responseWrapper.Data?.Any() == true)
                {
                    Roles = responseWrapper.Data.Select(item => new RoleModel()
                    {
                        RoleId = item.RoleId,
                        TenantId = item.TenantId,
                        TenantName = item.TenantName,
                        Description = item.Description,
                        Active = item.Active,
                        Name = item.Name,
                    }).ToList();
                    await InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper.Error.Errors.First().Message, false, Strings.Ok, null);
            }
        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        /// <summary>
        /// This method will be called from the component initialization.
        /// 
        /// This method is responsible for obtaining the list of users from
        /// API and load the same in the UsersList.
        /// </summary>
        /// <param name="page"></param>
        /// <returns></returns>
        private async Task GetUsersList(int page)
        {
            await IsBusyFor(async () =>
            {
                page = Math.Max(0, (page - 1) * RowsPerPage);
                ResponseWrapper<List<UserModel>> responseWrapper = await TerminalData.DataApi.UserSearch(new UserSearchRequest()
                {
                    Limit = RowsPerPage,
                    ReturnCount = true,
                    Offset = page,
                    Order = 1,
                    IncludeInactive = true,
                    SearchBy = SearchText,
                });

                if (responseWrapper != null && responseWrapper.IsSuccess)
                {
                    NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)responseWrapper.TotalCount / RowsPerPage));
                    UsersList.Clear();
                    UsersList = responseWrapper.Data ?? [];
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await ShowDialog("Error", responseWrapper.Error.Errors.First().Message, false, "Ok", null);
                }
            });
        }

        /// <summary>
        /// this method is bound with the UI componeent of the Add user.
        /// 
        /// On click of Add User button this method will be called.
        /// this method will pop the dialog to the user and providing the 
        /// provision to add the new user.
        /// </summary>
        private async void OnClickOfAddUser()
        {
            var parameters = new DialogParameters<AddEditUserDialogLayout>
            {
                { dialog => dialog.Roles, Roles },
            };
            var options = new DialogOptions() { BackdropClick = false, NoHeader = true, CloseButton = false, MaxWidth = MaxWidth.ExtraSmall, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "background-blur-class" };
            var confirmationDialog = await DialogService.ShowAsync<AddEditUserDialogLayout>(null, parameters, options);
            var result = await confirmationDialog.Result;
            if (result != null && !result.Canceled)
            {
                await GetUsersList(CurrentPage);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method will be called upon click of the delete icon action button.
        /// 
        /// Upon click, the method shows the dialog to the user for the confirmation about
        /// the user delete, upon positive response, the user will be deleted from the list.
        /// 
        /// This method is for single user delete procedure and not for the bulk delete option.
        /// </summary>
        /// <param name="user"></param>
        private async void OnClickOfDeleteUser(UserModel user)
        {
            bool isUserConfirmedForDelete = await ShowDialog
            (
                string.Format(Strings.DeleteDialogTitle, Strings.User),
                string.Format(Strings.DeleteDialogMsg, Strings.ThisUser),
                true,
                Strings.Delete,
                Strings.Cancel
            );
            if (isUserConfirmedForDelete)
            {
                DeleteUser(user);
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is bound with the edit icon present in the 
        /// listing of users.
        /// 
        /// On Click of the edit icon this method will be called.
        /// 
        /// This method will pop the dialog to user giving the provision
        /// to edit the user.
        /// </summary>
        /// <param name="user"></param>
        private async void OnClickOfEditUser(UserModel user)
        {
            var userToEdit = Utilities.Clone(user) ?? new UserModel();
            var parameters = new DialogParameters<AddEditUserDialogLayout>
            {
                { dialog => dialog.Roles, Roles.Clone() },
                { dialog => dialog.User, userToEdit },
            };
            var options = new DialogOptions() { BackdropClick = false, NoHeader = true, CloseButton = false, MaxWidth = MaxWidth.ExtraSmall, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "background-blur-class" };
            var confirmationDialog = await DialogService.ShowAsync<AddEditUserDialogLayout>(null, parameters, options);
            var result = await confirmationDialog.Result;
            if (result != null && !result.Canceled)
            {
                await GetUsersList(CurrentPage);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// this method is bound with the switch component of the listing.
        /// 
        /// Upon switch change the method will render the UI immediately
        /// and starting Task to place the API call for registering the user
        /// with whether user is activated or deactivated.
        /// </summary>
        /// 
        /// <param name="active">
        /// This param indicates the status of switch post user changes.
        /// 
        /// True :  if user was deactivated and switch got changed to activate.
        /// False:  If user was activated and switch got changed to deactivate.
        /// </param>
        /// 
        /// <param name="user">
        /// This param contains the user on which the operation has performed.
        /// </param>
        private void OnUserActivaionSwitchChange(bool active, UserModel user)
        {
            ResponseWrapper<UserModel>? updateResult;
            user.Active = active;
            InvokeAsync(StateHasChanged);
            Task.Run(async () =>
            {
                updateResult = await TerminalData.DataApi.UserUpdate(new UserCreateUpdateRequest()
                {
                    Active = active,
                    Name = user.Name,
                    UserId = user.UserId,
                    TenantRoles = user.TenantRoles,
                });
                if (updateResult.IsSuccess)
                {
                    user.Active = active;
                }
            });
        }

        /// <summary>
        /// This method removes the passed item from the item listing, bound with the UI
        /// which results in removing the item from the listing in UI.
        /// </summary>
        /// 
        /// <param name="item">
        /// This param contains the instance of ser on which the operation needs to be 
        /// performed.
        /// </param>
        private void DeleteUser(UserModel item)
        {
            try
            {
                UsersList.Remove(item);
                Task.Run(async () =>
                {
                    var deleteModel = new UserIdRequest()
                    {
                        UserId = item.UserId,
                    };

                    ResponseWrapper<MessageResponse> updateResult = await TerminalData.DataApi.UserDelete(deleteModel);
                    if (updateResult.IsSuccess)
                    {
                        if (!UsersList.Any() && CurrentPage > 1)
                        {
                            CurrentPage--;
                        }
                        await GetUsersList(CurrentPage);
                    }
                    else
                    {
                        await ShowDialog("Error", updateResult.Error.Errors.First().Message, false, "Ok", null);
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }

        /// <summary>
        /// This method will be called on Changes in the selected items listing.
        /// 
        /// This method is bound in the UI and will provide the callback upon 
        /// changes in the selection of the items.
        /// </summary>
        /// <param name="items"></param>
        private void OnSelectedItemsChanged(HashSet<UserModel> items)
        {
            SelectedItemsFromTable = items.ToList();
        }

        /// <summary>
        /// This method handles the pagination change
        /// </summary>
        /// <param name="i"></param>
        private async void PageChanged(int i)
        {
            try
            {
                SetLoading();
                CurrentPage = i;
                await GetUsersList(CurrentPage);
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
        /// This method is being used from the UI to identify the inactive items.
        /// 
        /// If there are any inactive items are there, the activate button will enable, 
        /// other wise deactivate button will be enabled for the user.
        /// 
        /// In case if chosen item has both active and inactive item in the list, both 
        /// buttons i.e. Acitvate and Deactivate buttons will be enabled for user.
        /// </summary>
        /// <param name="IsSelectedItemAreActive">
        /// True : If wanted to check for Deactivate button as it will check for any already active item.
        /// True : If wanted to check for Activate button as it will check for any already inactive item.
        /// </param>
        /// 
        /// <returns></returns>
        private bool CheckForActiveOrInactiveItem(bool IsSelectedItemAreActive)
        {
            return SelectedItemsFromTable.FirstOrDefault(item => item.Active == IsSelectedItemAreActive) != null;
        }

        /// <summary>
        /// This method will Reset the selection of items checked in table.
        /// 
        /// This method is called from either of the action from the 3 buttons from the
        /// bottom when any item is selected.
        /// </summary>
        private void ResetSelectionOfItems()
        {
            SelectedItemsFromTable = new List<UserModel>();
            UserGrid.SelectedItems.Clear();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the activate button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Activate button, this method will set the flag in the list IsItemActive
        /// to True, marking the items as selected and turning ON the switch in UI.
        /// </summary>
        private async Task OnClickOfActivateSelected()
        {
            int inactiveCount = SelectedItemsFromTable.Count(item => item.Active == false);
            foreach (var item in SelectedItemsFromTable)
            {
                if (item.Active == false)
                {
                    item.Active = true;
                    await InvokeAsync(StateHasChanged);
                    _ = Task.Run(async () =>
                    {
                        ResponseWrapper<UserModel> updateResult = await TerminalData.DataApi.UserUpdate(new UserCreateUpdateRequest()
                        {
                            Active = true,
                            Name = item.Name,
                            UserId = item.UserId,
                            TenantRoles = item.TenantRoles,
                        });
                        if (updateResult.IsSuccess)
                        {
                            item.Active = true;
                        }
                        else
                        {
                            item.Active = false;
                        }
                        _ = InvokeAsync(StateHasChanged);
                    });
                }
            }
            ResetSelectionOfItems();
            bool isInfoShownToUser = await ShowDialog
                (
                    string.Format(Strings.UpdateDialogTitle, inactiveCount == 1 ? Strings.User : Strings.Users),
                    string.Format(Strings.ItemActivated, inactiveCount, inactiveCount == 1 ? Strings.User : Strings.Users),
                    false,
                    Strings.Ok,
                    null
                );
            if (isInfoShownToUser)
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        private string GetActionButtonName(String action, string itemId)
        {
            return action + itemId;
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the Deactivate button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Deactivate button, this method will set the flag in the list IsItemActive
        /// to False, marking the items as Unselected and turning OFF the switch in UI.
        /// </summary>
        private async Task OnClickOfDeactivateSelected()
        {
            int activeCount = SelectedItemsFromTable.Count(item => item.Active == true);
            foreach (var item in SelectedItemsFromTable)
            {
                if (item.Active == true)
                {
                    item.Active = false;
                    _ = InvokeAsync(StateHasChanged);
                    _ = Task.Run(async () =>
                    {
                        ResponseWrapper<UserModel> updateResult = await TerminalData.DataApi.UserUpdate(new UserCreateUpdateRequest()
                        {
                            Active = false,
                            Name = item.Name,
                            UserId = item.UserId,
                            TenantRoles = item.TenantRoles,
                        });
                        if (updateResult.IsSuccess)
                        {
                            item.Active = false;
                        }
                        else
                        {
                            item.Active = true;
                        }
                        _ = InvokeAsync(StateHasChanged);
                    });

                }
            }
            ResetSelectionOfItems();
            bool isInfoShownToUser = await ShowDialog
                (
                    string.Format(Strings.UpdateDialogTitle, activeCount == 1 ? Strings.User : Strings.Users),
                    string.Format(Strings.ItemsDeactivated, activeCount, activeCount == 1 ? Strings.User : Strings.Users),
                    false,
                    Strings.Ok,
                    null
                );
            if (isInfoShownToUser)
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method is bound with the bottom option of 3 buttons, this method will be called
        /// upon click of the Delete button from the options present upon check box selection in 
        /// table.
        /// 
        /// Upon click of the Delete button, this method will Call upon the DeleteItem method to remove
        /// the selected items from the table.
        /// 
        /// This method will work on multiple items delete.
        /// </summary>
        private async void OnClickOfDeleteSelected()
        {
            int selectedUsersCount = SelectedItemsFromTable.Count;
            bool isDeletingSingleUser = selectedUsersCount == 1;
            bool isUserConfirmedForDelete = await ShowDialog
            (
                string.Format(Strings.DeleteDialogTitle, isDeletingSingleUser ? Strings.User : Strings.Users),
                string.Format(Strings.DeleteDialogMsg, isDeletingSingleUser ? Strings.ThisUser : Strings.TheseUsers),
                true,
                Strings.Delete,
                Strings.Cancel
            );
            if (isUserConfirmedForDelete)
            {
                SetLoading();
                foreach (var item in SelectedItemsFromTable)
                {
                    UsersList.Remove(item);
                    DeleteUser(item);
                }
                if (!UsersList.Any() && CurrentPage > 1)
                {
                    CurrentPage--;
                }
                await GetUsersList(CurrentPage);
                ResetSelectionOfItems();
                SetLoading(false);
                bool isInfoShownToUser = await ShowDialog
                (
                    string.Format(Strings.DeleteDialogTitle, isDeletingSingleUser ? Strings.User : Strings.Users),
                    string.Format(Strings.ItemDeletedSuccessfully, selectedUsersCount, isDeletingSingleUser ? Strings.User : Strings.Users),
                    false,
                    Strings.Ok,
                    null
                );
                if (isInfoShownToUser)
                {
                    await InvokeAsync(StateHasChanged);
                }
            }

        }
    }
}
