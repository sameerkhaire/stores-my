using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Notification;
using StoreInterface.Models.User;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.NotificationFeature
{
    public partial class NotificationManagement : AuthPageBase
    {
        private bool _isOutOfStockEmailChecked;
        public bool IsOutOfStockEmailChecked
        {
            get
            {
                return _isOutOfStockEmailChecked;
            }
            set
            {
                _isOutOfStockEmailChecked = value;
                if(!IsInitialDataSetup)
                    SelectedOutOfStockEmailUsersList = value && IsOutOfStockSMSChecked ? SelectedOutOfStockSmsUsersList.ToList() : new List<string>();
                InvokeAsync(StateHasChanged);
                
            }
        }
        private bool _isOutOfStockSMSChecked;
        public bool IsOutOfStockSMSChecked
        {
            get
            {
                return _isOutOfStockSMSChecked;
            }
            set
            {
                _isOutOfStockSMSChecked = value;
                if (!IsInitialDataSetup)
                    SelectedOutOfStockSmsUsersList = value && IsOutOfStockEmailChecked ? SelectedOutOfStockEmailUsersList.ToList() : new List<string>();
                InvokeAsync(StateHasChanged);
            }
        }
        private bool _isLowStockEmailChecked;
        public bool IsLowStockEmailChecked
        {
            get
            {
                return _isLowStockEmailChecked;
            }
            set
            {
                _isLowStockEmailChecked = value;
                if (!IsInitialDataSetup)
                    SelectedLowStockEmailUserList = value && IsLowStockSMSChecked ? SelectedLowStockSmsUserList.ToList() : new List<string>();
                InvokeAsync(StateHasChanged);
            }
        }

        private bool _isLowStockSMSChecked;
        public bool IsLowStockSMSChecked
        {
            get
            {
                return _isLowStockSMSChecked;
            }
            set
            {
                _isLowStockSMSChecked = value;
                if (!IsInitialDataSetup)
                    SelectedLowStockSmsUserList = value &&  IsLowStockEmailChecked ? SelectedLowStockEmailUserList.ToList() : new List<string>();
                InvokeAsync(StateHasChanged);
            }
        }
        [Inject] public IDialogService DialogService { get; set; }
        /// <summary>
        /// This param is bound with the validation of the field and will be updated
        /// based on required validations for the category
        /// </summary>
        private bool IsErrorToSelectShowOnButton = false;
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
        
        private List<NotificationModelCreateUpdateRequest> NotificationCreateList = new List<NotificationModelCreateUpdateRequest>();
        private List<NotificationModelCreateUpdateRequest> NotificationUpdateList = new List<NotificationModelCreateUpdateRequest>();
        private List<NotificationModelCreateUpdateRequest> NotificationDeleteList = new List<NotificationModelCreateUpdateRequest>();
        [Inject] ISnackbar? Snackbar { get; set; }


        private string _selectedLowStockEmailUsersShowOnButton = string.Empty;
        private string SelectedLowStockEmailUsersShowOnButton
        {
            get => _selectedLowStockEmailUsersShowOnButton;
            set
            {
                _selectedLowStockEmailUsersShowOnButton = value;
            }
        }
        private string _selectedLowStockSmsUsersShowOnButton = string.Empty;
        private string SelectedLowStockSmsUsersShowOnButton
        {
            get => _selectedLowStockSmsUsersShowOnButton;
            set
            {
                _selectedLowStockSmsUsersShowOnButton = value;
            }
        }
        private string _selectedOutOfStockEmailUsersShowOnButton = string.Empty;
        private string SelectedOutOfStockEmailUsersShowOnButton
        {
            get => _selectedOutOfStockEmailUsersShowOnButton;
            set
            {
                _selectedOutOfStockEmailUsersShowOnButton = value;
            }
        }
        private string _selectedOutOfStockSmsUsersShowOnButton = string.Empty;
        private string SelectedOutOfStockSmsUsersShowOnButton
        {
            get => _selectedOutOfStockSmsUsersShowOnButton;
            set
            {
                _selectedOutOfStockSmsUsersShowOnButton = value;
            }
        }
        private IEnumerable<string> _selectedOutOfStockEmailUsersList = new HashSet<string>();
        private IEnumerable<string> SelectedOutOfStockEmailUsersList
        {
            get => _selectedOutOfStockEmailUsersList;
            set
            {
                _selectedOutOfStockEmailUsersList = value;
                SelectedOutOfStockEmailUsersShowOnButton = GetMultiSelectionString(SelectedOutOfStockEmailUsersList.ToList());
            }
        }
        private IEnumerable<string> _selectedOutOfStockSmsUsersList = new HashSet<string>();
        private IEnumerable<string> SelectedOutOfStockSmsUsersList
        {
            get => _selectedOutOfStockSmsUsersList;
            set
            {
                _selectedOutOfStockSmsUsersList = value;
                SelectedOutOfStockSmsUsersShowOnButton = GetMultiSelectionString(SelectedOutOfStockSmsUsersList.ToList());
            }
        }
        private IEnumerable<string> _selectedLowStockEmailUserList = new HashSet<string>();
        private IEnumerable<string> SelectedLowStockEmailUserList
        {
            get => _selectedLowStockEmailUserList;
            set
            {
                _selectedLowStockEmailUserList = value;
                SelectedLowStockEmailUsersShowOnButton = GetMultiSelectionString(SelectedLowStockEmailUserList.ToList());
            }
        }
        private IEnumerable<string> _selectedLowStockSmsUserList = new HashSet<string>();
        private IEnumerable<string> SelectedLowStockSmsUserList
        {
            get => _selectedLowStockSmsUserList;
            set
            {
                _selectedLowStockSmsUserList = value;
                SelectedLowStockSmsUsersShowOnButton = GetMultiSelectionString(SelectedLowStockSmsUserList.ToList());
            }
        }

        public NotificationModel? LastOutofStockConifguration;
        public NotificationModel? LastLowStockConifguration;
        private bool IsInitialDataSetup { get; set; }
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Notifications;
            }
            await GetUsersList(0);
            await GetNotificationsConfiguration();
        }

        private async Task GetNotificationsConfiguration()
        {
            var result = await TerminalData.DataApi.NotificationSearch();
            if (result.IsSuccess && result.Data!=null && result.Data.Count > 0)
            {
                var outOfStockConfiguration = result.Data.FirstOrDefault(x => x.NotificationType == NotificationType.OutOfStock);
                if(outOfStockConfiguration!=null)
                    LastOutofStockConifguration = outOfStockConfiguration;
                var lowStockConfiguration = result.Data.FirstOrDefault(x => x.NotificationType == NotificationType.LowStock);
                if (lowStockConfiguration != null)
                    LastLowStockConifguration = lowStockConfiguration;
                SetupDetails();
            }
        }

        /// <summary>
        /// This method is used to setup the initial details for the notification page.
        /// </summary>
        private async void SetupDetails()
        {
            try
            {
                IsInitialDataSetup = true;
                ResetState();
                if (LastOutofStockConifguration != null)
                {
                    if ((LastOutofStockConifguration.Email?.Count ?? 0) > 0)
                    {
                        IsOutOfStockEmailChecked = true;
                        SelectedOutOfStockEmailUsersList = GetNamesForSelectedEmails(LastOutofStockConifguration.Email.ToList());

                    }
                    if ((LastOutofStockConifguration.Sms?.Count ?? 0) > 0)
                    {
                        IsOutOfStockSMSChecked = true;
                        SelectedOutOfStockSmsUsersList = GetNamesForSelectedEmails(LastOutofStockConifguration.Sms.ToList());
                    }
                }
                if (LastLowStockConifguration != null)
                {
                    if ((LastLowStockConifguration.Email?.Count ?? 0) > 0)
                    {
                        IsLowStockEmailChecked = true;
                        SelectedLowStockEmailUserList = GetNamesForSelectedEmails(LastLowStockConifguration.Email.ToList());
                    }
                    if ((LastLowStockConifguration.Sms?.Count ?? 0) > 0)
                    {
                        IsLowStockSMSChecked = true;
                        SelectedLowStockSmsUserList = GetNamesForSelectedEmails(LastLowStockConifguration.Sms.ToList());
                    }
                }
            }
            catch(Exception ex)
            {
                Console.WriteLine($"Exception while setting up notification details {ex.StackTrace}");
            }
            finally
            {
                IsInitialDataSetup = false;
                await InvokeAsync(StateHasChanged);
            }
            
        }

        private void ResetState()
        {
            IsOutOfStockEmailChecked = false;
            IsOutOfStockSMSChecked = false;
            IsLowStockEmailChecked = false;
            IsLowStockSMSChecked = false;
        }

        /// <summary>
        /// This method fetches the list of users from the API.
        /// </summary>
        /// <param name="page"></param>
        /// <returns></returns>
        private async Task GetUsersList(int page)
        {
            ResponseWrapper<List<UserModel>> responseWrapper = await TerminalData.DataApi.UserSearch(new UserSearchRequest()
            {
                Limit = int.MaxValue,
                ReturnCount = true,
                Offset = page,
                Order = 1,
                IncludeInactive = false,
            });

            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                UsersList.Clear();
                if (responseWrapper.Data?.Any() == true)
                {
                    UsersList = responseWrapper.Data.Select(item => new UserModel()
                    {
                        UserId = item.UserId,
                        SupportRoles = item.SupportRoles,
                        TenantRoles = item.TenantRoles,
                        Active = item.Active,
                        Name = item.Name,
                        
                    }).ToList();
                    await InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog("Error", responseWrapper.Error.Errors.First().Message, false, "Ok", null);
            }
        }

        /// <summary>
        /// This method is used for saving the notification.
        /// </summary>
        /// <returns></returns>
        private async Task Save()
        {
            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;

            if (!Validate())
            {
                Snackbar.Add("Please select at least one user to receive the notification.", Severity.Warning);
                return;
            }

            try
            {
                NotificationDeleteList.Clear();
                NotificationUpdateList.Clear();
                NotificationCreateList.Clear();

                // Process Out of Stock notifications
                ProcessNotificationConfig(
                    NotificationType.OutOfStock,
                    IsOutOfStockEmailChecked,
                    IsOutOfStockSMSChecked,
                    LastOutofStockConifguration,
                    GetEmailForSelectedUsers(SelectedOutOfStockEmailUsersList.ToList()),
                    GetEmailForSelectedUsers(SelectedOutOfStockSmsUsersList.ToList()));

                // Process Low Stock notifications
                ProcessNotificationConfig(
                    NotificationType.LowStock,
                    IsLowStockEmailChecked,
                    IsLowStockSMSChecked,
                    LastLowStockConifguration,
                    GetEmailForSelectedUsers(SelectedLowStockEmailUserList.ToList()),
                    GetEmailForSelectedUsers(SelectedLowStockSmsUserList.ToList()));

                SetLoading(true);

                // DELETE
                foreach (var item in NotificationDeleteList)
                {
                    try
                    {
                        var result = await TerminalData.DataApi.NotificationDelete(new NotificationIdRequest
                        {
                            NotificationId = item.NotificationId,
                        });
                        if (result.IsSuccess)
                        {
                            if(item.NotificationType == NotificationType.OutOfStock)
                            {
                                LastOutofStockConifguration = null;
                            }
                            else if (item.NotificationType == NotificationType.LowStock)
                            {
                                LastLowStockConifguration = null;
                            }
                        }
                        else
                        {
                            Snackbar.Add(result.Error.Message, Severity.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Delete failed for ID {item.NotificationId}: {ex.Message}");
                    }
                }

                // UPDATE
                foreach (var item in NotificationUpdateList)
                {
                    try
                    {
                        var result = await TerminalData.DataApi.NotificationUpdate(item);
                        if (result.IsSuccess)
                        {
                            HandleNotificationResult(result.Data);
                        }
                        else
                        {
                            Snackbar.Add(result.Error.Message, Severity.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Update failed for ID {item.NotificationId}: {ex.Message}");
                    }
                }

                // CREATE
                foreach (var item in NotificationCreateList)
                {
                    try
                    {
                       var result = await TerminalData.DataApi.NotificationCreate(item);
                        if (result.IsSuccess && result.Data!=null)
                        {
                            HandleNotificationResult(result.Data);
                        }
                        else
                        {
                            Snackbar.Add(result.Error.Message, Severity.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Create failed for Type {item.NotificationType}: {ex.Message}");
                    }
                }
                await GetNotificationsConfiguration();
                Snackbar.Add(Strings.NotificationSuccessMessage, Severity.Success, config =>
                {
                    config.Icon = Icons.Material.Outlined.Check;
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Notification Save Error] {ex}");
                Snackbar.Add(Strings.NotificationFailedMessage, Severity.Error);
            }
            finally
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This will handle the api result and update the last configuration based on the notification type.
        /// </summary>
        /// <param name="data"></param>
        private void HandleNotificationResult(NotificationModel data)
        {
            if(data.NotificationType == NotificationType.OutOfStock)
            {
                LastOutofStockConifguration = data;
            }
            else if(data.NotificationType == NotificationType.OutOfStock)
            {
                LastLowStockConifguration = data;
            }
        }

        /// <summary>
        /// This method processes the notification configuration based on the provided parameters.
        /// </summary>
        /// <param name="notificationType"></param>
        /// <param name="isEmailChecked"></param>
        /// <param name="isSmsChecked"></param>
        /// <param name="lastConfiguration"></param>
        /// <param name="emailUsersList"></param>
        /// <param name="smsUsersList"></param>
        private void ProcessNotificationConfig(NotificationType notificationType, bool isEmailChecked, bool isSmsChecked, NotificationModel? lastConfiguration, IEnumerable<string> emailUsersList, IEnumerable<string> smsUsersList)
        {
            int emailCount = lastConfiguration?.Email?.Count ?? 0;
            int smsCount = lastConfiguration?.Sms?.Count ?? 0;

            // Delete check - both email and SMS are unchecked but exist in configuration

            if (!isEmailChecked && !isSmsChecked && (emailCount > 0 || smsCount > 0))
            {
                NotificationDeleteList.Add(new NotificationModelCreateUpdateRequest
                {
                    NotificationId = lastConfiguration.NotificationId,
                    NotificationType = notificationType
                });
            }
            //
            else if (emailCount == 0 && smsCount == 0 && (isEmailChecked || isSmsChecked))
            {
                NotificationCreateList.Add(new NotificationModelCreateUpdateRequest
                {
                    NotificationType = notificationType,
                    Email = emailUsersList.Any() ? emailUsersList.ToList() : new List<string>(),
                    Sms = smsUsersList.Any() ? smsUsersList.ToList() : new List<string>()
                });
            }
            else if ((emailCount > 0 && !isEmailChecked) || (smsCount > 0 && !isSmsChecked) || (isEmailChecked && emailCount > 0) ||(isSmsChecked && smsCount > 0))
            {
                NotificationUpdateList.Add(new NotificationModelCreateUpdateRequest
                {
                    NotificationId = lastConfiguration.NotificationId,
                    NotificationType = notificationType,
                    Email = emailUsersList.Any() ? emailUsersList.ToList() : new List<string>(),
                    Sms = smsUsersList.Any() ? smsUsersList.ToList() : new List<string>()
                });
            }

        }

        /// <summary>
        /// This method validates the selected checkboxes and their corresponding user lists.
        /// </summary>
        /// <returns></returns>
        private bool Validate()
        {
            // Case: Nothing is selected – it's valid
            if (!IsOutOfStockEmailChecked &&
                !IsOutOfStockSMSChecked &&
                !IsLowStockEmailChecked &&
                !IsLowStockSMSChecked)
            {
                return true;
            }

            // Case: If any checkbox is selected, ensure the respective list has values
            if ((IsOutOfStockEmailChecked && SelectedOutOfStockEmailUsersList.Count() == 0) ||
                (IsOutOfStockSMSChecked && SelectedOutOfStockSmsUsersList.Count() == 0) ||
                (IsLowStockEmailChecked && SelectedLowStockEmailUserList.Count() == 0) ||
                (IsLowStockSMSChecked && SelectedLowStockSmsUserList.Count() == 0))
            {
                // Validation failed
                return false;
            }

            // All selected checkboxes have corresponding non-empty lists
            return true;
        }

        private async Task Cancel()
        {
            await ShowCancelDialog();
        }
        /// <summary>
        /// This method handles the cancel action and shows a confirmation dialog.
        /// </summary>
        /// <returns></returns>
        private async Task ShowCancelDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                 { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                 { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                 { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                 { dialog => dialog.Color, Color.Error },
                 { dialog => dialog.IsShowNegativeButton, true},
                 { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                 { dialog => dialog.VariantData, Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await confirmationDialog.Result;
            if (result != null && result.Canceled)
            {
                confirmationDialog.Close();
                SetupDetails();
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        /// <summary>
        /// This function returns the email for the selected users.
        /// </summary>
        /// <param name="selectedUsersList"></param>
        /// <returns></returns>
        private List<string> GetEmailForSelectedUsers(List<string> selectedUsersList)
        {
            return UsersList
                .Where(x => selectedUsersList.Contains(x.Name))
                .Select(x => x.UserId)
                .ToList();

        }
        /// <summary>
        /// This function retrns the names for the selected emails.
        /// </summary>
        /// <param name="selectedEmailList"></param>
        /// <returns></returns>
        private List<string> GetNamesForSelectedEmails(List<string> selectedEmailList)
        {
            return UsersList
              .Where(x => selectedEmailList.Contains(x.UserId))
              .Select(x => x.Name)
              .ToList();
        }

        /// <summary>
        /// This function is responsible for handling the copy button click event.
        /// </summary>
        /// <param name="action"></param>
        private void OnCopyButtonClicked(string action)
        {
            switch (action)
            {
                case "OutOfStockSmsToEmail":
                    //Copy SMS User list to email user list for out of stock alert
                    SelectedOutOfStockEmailUsersList = SelectedOutOfStockSmsUsersList;
                    SelectedOutOfStockEmailUsersShowOnButton = GetMultiSelectionString(SelectedOutOfStockEmailUsersList.ToList());
                    break;
                case "OutOfStockEmailToSMS":
                    //Copy Email User list to SMS user list for out of stock alert
                    SelectedOutOfStockSmsUsersList = SelectedOutOfStockEmailUsersList;
                    SelectedOutOfStockSmsUsersShowOnButton = GetMultiSelectionString(SelectedOutOfStockSmsUsersList.ToList());
                    break;
                case "LowStockSmsToEmail":
                    //Copy SMS User list to email user list for low stock alert
                    SelectedLowStockEmailUserList = SelectedLowStockSmsUserList;
                    SelectedLowStockEmailUsersShowOnButton = GetMultiSelectionString(SelectedLowStockEmailUserList.ToList());
                    break;
                case "LowStockEmailToSMS":
                    //Copy Email User list to SMS user list for low stock alert
                    SelectedLowStockSmsUserList = SelectedLowStockEmailUserList;
                    SelectedLowStockSmsUsersShowOnButton = GetMultiSelectionString(SelectedLowStockSmsUserList.ToList());
                    break;
            }
        }
        /// <summary>
        /// Below function is responsible for fetching the list of strings and concating them with ", ".
        /// The string data contains list of item category.
        /// </summary>
        /// <param name="selectedValues"></param>
        /// <returns></returns>
        private string GetMultiSelectionString(List<string> selectedValues)
        {
            return $"{string.Join(", ", selectedValues.Select(x => x))}";
        }

    }
}
