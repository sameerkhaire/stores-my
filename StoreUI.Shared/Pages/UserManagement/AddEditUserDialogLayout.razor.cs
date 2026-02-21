using Common.Utility.Comparers.Events;
using EmbeddedApiInterface.Service;
using EmbeddedApiInterface.Validators;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Location;
using StoreInterface.Models.Role;
using StoreInterface.Models.User;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Pages.Base;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace StoreUI.Pages.Pages.UserManagement
{
    public partial class AddEditUserDialogLayout : AuthPageBase
    {
        [Inject] IDialogService DialogService { get; set; }
        [Inject] ISnackbar Snackbar { get; set; }
        [Inject] IJSRuntime JSRuntimeObj { get; set; }

        private LocationModelComparer _locationModelComparer = new();

        private string LocationPlaceholder =>
            SelectedLocations.IsNullOrEmpty() ? Strings.AllLocations : Strings.SelectLocations;

        /// <summary>
        /// This param contains user instance passed from the calling
        /// componeent.
        /// 
        /// If user is Passed from outside, this component will act as 
        /// Edit flow.
        /// 
        /// If user is not passed from outside, this component will act
        /// as Add flow.
        /// 
        /// In this instance, Name will have 128 character limit, Email 
        /// will have 255 character limit.
        /// 
        /// </summary>
        [Parameter]
        public UserModel User { get; set; } = new UserModel();

        /// <summary>
        /// This param contains the roles passed from the calling component.
        /// 
        /// This list is used to show the list of roles in the dialog from which
        /// user can select the role to assign.
        /// </summary>
        [Parameter, Required]
        public List<RoleModel> Roles { get; set; }

        /// <summary>
        /// This param contains the list of roles selected by the user in the dialog.
        /// 
        /// It is used to track which roles the user has selected to assign during
        /// user creation or editing.
        /// 
        /// This param is used in role validation (<c>ValidateRole()</c>), in preparing
        /// the user roles for API requests (<c>GetSelectedUserRoles()</c>), and for 
        /// displaying selected roles in the UI.
        /// </summary>
        public List<RoleModel> SelectedRoles { get; set; } = [];

        private IReadOnlyCollection<LocationModel> SelectedLocations { get; set; } = [];

        private List<LocationModel> AvailableLocations { get; set; } = [];

        private List<LocationModel> Locations { get; set; } = [];

        /// <summary>
        /// This param contain the old user data, useful for the edit flow.
        /// </summary>
        private UserModel OldUser = new UserModel();

        /// <summary>
        /// Reference to the MudDialog instance, provided via cascading parameters.
        /// Used to control the dialog's behavior.
        /// </summary>
        [CascadingParameter]
        private MudDialogInstance? MudDialog { get; set; }

        /// <summary>
        /// This param is bound with the UI component of the password field.
        /// 
        /// Below are the validations for it.
        /// 
        /// be between 12 and 128 characters (This has been kept in API as well.)
        /// contain not more than 2 identical characters in a row
        /// must meet at least 3 of the 4 rules:
        /// 
        /// 1 uppercase letter(A-Z)
        /// 1 lowercase letter(a-z)
        /// 1 digit(0-9)
        /// 1 special character
        /// </summary>
        public string Password { get; set; } = string.Empty;
        /// <summary>
        /// This param is bound to PhoneNumber field's validation message
        /// param. Useful to show the custom message to the component
        /// </summary>
        private string PhoneNumberErrorText = string.Empty;
        /// <summary>
        /// This param is bound to Name field's validation message
        /// param. Useful to show the custom message to the component
        /// </summary>
        private string NameErrorText = string.Empty;

        /// <summary>
        /// This param is bound to Email field's validation message
        /// param. Useful to show the custom message to the component
        /// </summary>
        private string EmailIdErrorText = string.Empty;

        /// <summary>
        /// This param is bound to Password field's validation message
        /// param. Useful to show the custom message to the component
        /// </summary>
       // private string PasswordErrorText = string.Empty;

        /// <summary>
        /// This param is bound to Name field's validation flag
        /// param. Useful to trigger the validation.
        /// </summary>
        private bool IsErrorForProperName = false;

        /// <summary>
        /// This param is bound to Email field's validation flag
        /// param. Useful to trigger the validation.
        /// </summary>
        private bool IsErrorForProperEmail = false;

        /// <summary>
        /// This param is bound to Password field's validation flag
        /// param. Useful to trigger the validation.
        /// </summary>
     //   private bool IsErrorForProperPassword = false;

        /// <summary>
        /// This param contains the error message related to role selection 
        /// validation.
        /// 
        /// It is a string property that holds the error message to be displayed
        /// when the user fails to select a role.
        /// 
        /// This param is set in <c>ValidateRole()</c> and checked in 
        /// <c>CheckForValidationClearance()</c> to determine if the validation passes.
        /// 
        /// It is also bound to the UI to display the error message for role selection.
        /// </summary>
        private string ErrorMsgForSelectionOfRole { get; set; } = string.Empty;

        /// <summary>
        /// This param is bound to Password field to show the password
        /// field or hide it.
        /// </summary>
        private bool IsPasswordVisible = false;

        /// <summary>
        /// This param is bound to the UI component of the save button.
        /// 
        /// This will disable the button incase of checking the existing 
        /// user with the email Id and will be back enabled.
        /// </summary>
        private bool IsSaveButtonDisabled = false;

        /// <summary>
        /// Indicates whether the phone number field has a validation error.
        ///
        /// This param is used to track the validation state of the phone
        /// number input.
        ///
        /// If set to true, it means the entered phone number is invalid and
        /// an error message should be displayed in the UI.
        /// </summary>
        private bool IsErrorForProperPhoneNumber = false;

        /// <summary>
        /// Stores the error message related to phone number validation.
        ///
        /// This parameter is used to display a custom error message in the
        /// UI when the entered phone number is invalid.
        ///
        /// It is updated during validation checks and shown to the user to
        /// indicate the specific reason for the validation failure.
        /// </summary>
        private string IsErrorForProperPhoneNumberMsg = string.Empty;

        private bool IsBrowser => OperatingSystem.IsBrowser();

        /// <summary>
        /// This param is bound to the UI component of the Email field.
        /// 
        /// This param is bound to Password set field from API as it will
        /// make the edit field non editable in case of edit flow.
        /// </summary>
        private bool isEmailFieldReadOnly = false;
        private bool IsEmailFieldReadOnly
        {
            get => isEmailFieldReadOnly;
            set
            {
                isEmailFieldReadOnly = value;
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This param shows the selected roles in string format and
        /// will be visible to the user in the component of the multi-
        /// select dropdown.
        /// </summary>
        private String selectedRoleName = string.Empty;
        public String SelectedRoleName
        {
            get => selectedRoleName;
            set
            {
                selectedRoleName = value;
                //SelectedRole = Roles.FirstOrDefault(x => x.Name == value);
            }
        }

        /// <summary>
        /// The phone number entered or loaded from the API, always formatted as XXX-XXX-XXXX.
        /// </summary>
        private string _phoneNumber = String.Empty;

        /// <summary>
        /// Gets or sets the phone number for the user, applying formatting on assignment if needed.
        /// </summary>
        public string PhoneNumber
        {
            get => _phoneNumber;
            set
            {
                _phoneNumber = value;
            }
        }

        /// <summary>
        /// Returns the display name of a role for use in UI components such as
        /// dropdowns.
        /// 
        /// <para>
        /// <b>Use of this method:</b>
        /// Used to provide a string representation of a <see cref="RoleModel"/> 
        /// for display purposes.
        /// </para>
        /// 
        /// <para>
        /// <b>From where it is being called:</b> 
        /// Typically called by UI elements (e.g., MudBlazor select or multi-select)
        /// to show the role name.
        /// </para>
        /// 
        /// </summary>
        /// 
        /// <param name="role">
        /// The <see cref="RoleModel"/> instance to display.
        /// </param>
        /// 
        /// <returns>
        /// Returns the <c>Name</c> property of the <see cref="RoleModel"/>
        /// if not null; otherwise, returns an empty string.
        /// </returns>
        private string DisplayFunc(RoleModel? role)
        {
            if (role != null)
            {
                return role.Name;
            }
            return string.Empty;
        }

        /// <summary>
        /// Handles changes to the phone number input. Formats the input as a US phone number,
        /// and updates the User.CellPhone property with the formatted value.
        /// </summary>
        /// <param name="input">The input string from the UI, which may include non-digit characters.</param>
        private void OnPhoneNumberChanged(string input)
        {
            var raw = new string(input?.Where(char.IsDigit).ToArray() ?? Array.Empty<char>());
            if (raw.Length > 10) raw = raw.Substring(0, 10);
            var formatted = FormatAsPhone(raw);

            if (_phoneNumber != formatted)
            {
                _phoneNumber = formatted;
                User.CellPhone = _phoneNumber;

                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Formats a raw digit string as a US phone number (XXX-XXX-XXXX).
        /// </summary>
        /// <param name="digits">A string containing only numeric digits.</param>
        /// <returns>
        /// The formatted phone number. If fewer than 4 digits, returns the input unchanged.
        /// </returns>
        private string FormatAsPhone(string digits)
        {
            if (digits.Length <= 3)
                return digits;
            if (digits.Length <= 6)
                return $"{digits.Substring(0, 3)}-{digits.Substring(3)}";
            return $"{digits.Substring(0, 3)}-{digits.Substring(3, 3)}-{digits.Substring(6)}";
        }

        /// <summary>
        /// Called when the component is initialized.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            await IsBusyFor(async () =>
            {
                if (!User.UserId.IsNullOrEmpty())
                {
                    FetchUserRoleAndSetInUI();
                    OldUser = User.Clone();
                    _phoneNumber = FormatAsPhone(User.CellPhone);
                    IsEmailFieldReadOnly = true;
                }
                else
                {
                    User.PasswordSet = false;
                    User.Active = true;
                }

                await GetLocations();
                await InvokeAsync(StateHasChanged);
            });
        }
        /// <summary>
        /// This method is used to fetch the user roles and set them in the UI of 
        /// mutli-select dropdown as default selected value.
        /// </summary>
        private void FetchUserRoleAndSetInUI()
        {
            SelectedRoles.Clear();
            SelectedRoles.AddRange(Roles.Where(role => User.TenantRoles.Any(userRole => userRole.RoleName == role.Name)).ToList());
            /*var selectedRoleNames = User.TenantRoles.Select(item => item.RoleName).ToList();
            SelectedRolesOptions = selectedRoleNames;
            SelectedRoleName = string.Join(", ", selectedRoleNames);*/
        }

        /// <summary>
        /// This method will be called when email field looses the focus.
        /// 
        /// On the focus loose, it will check if the email is valid or not.
        /// If Email turns out to be in valid format, then it will check 
        /// whether any user exist with the same email ID or not.
        /// 
        /// If exist, then name and roles will be prefilled and email field 
        /// will be marked as read only. Also the dialog will change to edit
        /// dialog.
        /// 
        /// Upon clearning the field of the email, the dialog will also turns 
        /// back to the Add dialog.
        /// </summary>
        private async void OnEmailLosingFocus()
        {
            var email = User.UserId.Trim();

            if (email.IsNullOrEmpty() || !Regex.IsMatch(email, AppStrings.AllowedEmailPattern))
                return;

            await IsBusyFor(async () =>
            {
                IsSaveButtonDisabled = true;
                UserIdRequest searchedUser = new()
                {
                    UserId = email.Trim(),
                };
                ResponseWrapper<UserModel> responseWrapper = await TerminalData.DataApi.UserGet(searchedUser);
                if (responseWrapper != null && responseWrapper.IsSuccess && responseWrapper?.Data != null)
                {
                    User = responseWrapper?.Data ?? User;
                    IsEmailFieldReadOnly = true;
                    FetchUserRoleAndSetInUI();
                    ResetValidationFlags();
                }
                IsSaveButtonDisabled = false;
                await InvokeAsync(StateHasChanged);
            });
        }

        /// <summary>
        /// This method is called when the save button is clicked.
        /// 
        /// At first all the validations will be checked for the fields.
        /// 
        /// With every check of validation if passes, it will check
        /// for edit or add flow and call the respective API.
        /// </summary>
        private async void OnSaveClicked()
        {
            ResetErrorForPhoneNumber();
            if (CheckForValidationClearance())
            {
                await IsBusyFor(async () =>
                {
                    var userRoles = await GetSelectedUserRoles();
                    UserCreateUpdateRequest newUser = new()
                    {
                        Name = User.Name.Trim(),
                        UserId = User.UserId.Trim(),
                        CellPhone = GetUserPhoneNumber(),
                        Active = User.Active,
                        TenantRoles = userRoles,
                        Locations = SelectedLocations.Select(loc => loc.LocationId).ToHashSet()
                    };
                    if (OldUser.UserId.IsNullOrEmpty())
                    {
                        if (IsEmailFieldReadOnly)
                        {
                            var result = await EditExistingUser(newUser);
                            if (result)
                            {
                                MudDialog?.Close();
                            }
                        }
                        else
                        {
                            var result = await AddNewUser(newUser);
                            if (result)
                            {
                                MudDialog?.Close();
                            }
                        }
                    }
                    else
                    {
                        var result = await EditExistingUser(newUser);
                        if (result)
                        {
                            MudDialog?.Close();
                        }
                    }
                });
            }
        }

        /// <summary>
        /// Retrieves the user's phone number in a normalized format by removing
        /// any hyphens.
        /// <para>
        /// <b>Use of this param:</b> This method is used to obtain the phone
        /// number for the user, ensuring it is in a clean format (without hyphens)
        /// before sending it to the API or using it elsewhere in the application.
        /// </para>
        /// <para>
        /// <b>From where it is being called:</b> This method is called internally
        /// from the <c>OnSaveClicked()</c> method when preparing the
        /// <c>UserCreateUpdateRequest</c> for user creation or update.
        /// </para>
        /// <para>
        /// <b>Return type:</b> Returns a <c>string</c> representing the normalized
        /// phone number.
        /// </para>
        /// </summary>
        private string GetUserPhoneNumber()
        {
            var phoneNumber = User.CellPhone.Trim().Replace("-", string.Empty) ?? string.Empty;
            return phoneNumber;
        }

        /// <summary>
        /// This method is used to get the selected roles from the multi-select dropdown
        /// and search from the roles list to get the role ID and other details.
        /// 
        /// This method prepares and provides the list of roles instance based on the selected roles.
        /// </summary>
        /// <returns></returns>
        private async Task<List<UserRoleInfo>> GetSelectedUserRoles()
        {
            List<UserRoleInfo> userRoleInfoList = new List<UserRoleInfo>();
            await Task.Run(() =>
            {
                foreach (var role in Roles)
                {
                    if (SelectedRoles.Any(chosenRole => chosenRole.Name == role.Name))
                    {
                        UserRoleInfo userRoleInfo = new UserRoleInfo
                        {
                            RoleId = role.RoleId,
                            RoleName = role.Name,
                            TenantId = role.TenantId,
                            TenantName = role.TenantName,
                        };
                        userRoleInfoList.Add(userRoleInfo);
                    }
                }
            });
            return userRoleInfoList;
        }

        /// <summary>
        /// This method is used to add a new user in the system.
        /// 
        /// This method is called from the save button click method.
        /// 
        /// Once received the response success for the API for the user.
        /// Password API will trigger to set the password for the user.
        /// </summary>
        /// 
        /// <param name="newUser">
        /// New user instance will needs to be added as new user.
        /// </param>
        /// 
        /// <returns></returns>
        private async Task<bool> AddNewUser(UserCreateUpdateRequest newUser)
        {
            ResponseWrapper<UserModel> responseWrapper = await TerminalData.DataApi.UserCreate(newUser);
            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                if (responseWrapper.Data != null)
                {

                    User = responseWrapper.Data;
                    // Note : Password field is commented out as Admin can no longer allow to set password for the users
                    /*var passwordReq = new UserPasswordUpdateRequest()
                    {
                      //  UserId = User.UserId.Trim(),
                        NewPassword = Password.Trim(),
                    };
                    ResponseWrapper<UserModel> passwordResponseWrapper = await TerminalData.DataApi.UserUpdatePassword(passwordReq);
                    Console.WriteLine("\n\nPASSWORD REQ API => \n\n" + Utilities.SerializedModelDataToString<UserPasswordUpdateRequest>(passwordReq));
                    Console.WriteLine("\n\nPASSWORD RES API => \n\n" + Utilities.SerializedModelDataToString<ResponseWrapper<UserModel>>(passwordResponseWrapper));
                    if (passwordResponseWrapper != null && passwordResponseWrapper.IsSuccess && passwordResponseWrapper.Data != null)
                    {
                        if (passwordResponseWrapper.Data != null)
                        {
                            await InvokeAsync(StateHasChanged);
                        }
                    }*/
                    await InvokeAsync(StateHasChanged);
                    return true;
                }
                else
                {
                    ShowSnackbar(responseWrapper.Error.Errors.First().Message, Severity.Error);
                    return false;
                }
            }
            else
            {
                ShowSnackbar(responseWrapper.Error.Errors.First().Message, Severity.Error);
                return false;
            }
        }

        /// <summary>
        /// This method is used to edit the existing user in the system.
        /// </summary>
        /// 
        /// <param name="newUser">
        /// New user instance will needs to be added as new user.
        /// </param>
        /// 
        /// <returns></returns>
        private async Task<bool> EditExistingUser(UserCreateUpdateRequest newUser)
        {
            ResponseWrapper<UserModel> responseWrapper = await TerminalData.DataApi.UserUpdate(newUser);
            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                if (responseWrapper.Data != null)
                {
                    User = responseWrapper.Data;
                    return true;
                }
                else
                {
                    ShowSnackbar(responseWrapper.Error.Errors.First().Message, Severity.Error);
                    return false;
                }
            }
            else
            {
                ShowSnackbar(responseWrapper.Error.Errors.First().Message, Severity.Error);
                return false;
            }
        }

        /// <summary>
        /// Sets the error state and message for the phone number field validation.
        /// <para>
        /// <b>Use of this param:</b> This method updates the <c>IsErrorForProperPhoneNumber</c>
        /// flag to indicate a validation error for the phone number field,
        /// and sets <c>IsErrorForProperPhoneNumberMsg</c> to the provided error
        /// message.
        ///
        /// These are used to display validation feedback in the UI.
        /// </para>
        /// <para>
        /// <b>From where it is being called:</b> This method is called internally
        /// from the <c>ValidatePhone()</c> method when the entered phone number is invalid.
        /// </para>
        /// <para>
        /// <b>Parameters accepted:</b> <c>errorMsg</c> - The error message to display
        /// for the phone number validation failure.
        /// </para>
        /// </summary>
        private void SetErrorForPhoneNumber(string errorMsg)
        {
            IsErrorForProperPhoneNumber = true;
            IsErrorForProperPhoneNumberMsg = errorMsg;
        }

        /// <summary>
        /// Resets the error state and message for the phone number field validation.
        /// <para>
        /// <b>Use of this param:</b> This method clears the
        /// <c>IsErrorForProperPhoneNumber</c>
        /// flag and the <c>IsErrorForProperPhoneNumberMsg</c> message, indicating that
        /// there is no validation error for the phone number field.
        /// </para>
        /// <para>
        /// <b>From where it is being called:</b> This method is called internally from
        /// the <c>ValidatePhone()</c> method and before validation checks in
        /// <c>OnSaveClicked()</c>
        /// to ensure the phone number error state is reset.
        /// </para>
        /// </summary>
        private void ResetErrorForPhoneNumber()
        {
            IsErrorForProperPhoneNumber = false;
            IsErrorForProperPhoneNumberMsg = string.Empty;
        }

        /// <summary>
        /// This method is used to check the validation clearance 
        /// for the fields
        /// 
        /// Post checking all fields valiations, it will check if 
        /// the email field is readonly or not.
        /// 
        /// If it is readonly meaning the edit flow will be triggered 
        /// and the password field validations will not be considered. 
        /// otherwise it will be considered.
        /// </summary>
        /// <returns>
        /// True: if all validations are passed.
        /// False: if any validation is failed.
        /// </returns>
        private bool CheckForValidationClearance()
        {
            ValidateUserName();
            ValidateEmail();
            ValidatePhone();
            //ValidatePassword();
            ValidateRole();
            return !(IsErrorForProperName || IsErrorForProperEmail || !ErrorMsgForSelectionOfRole.IsNullOrEmpty() || IsErrorForProperPhoneNumber);
        }

        /// <summary>
        /// This method is used to validate the user name field.
        /// </summary>
        private void ValidateUserName()
        {
            if (User.Name.Trim().IsNullOrEmpty())
            {
                NameErrorText = string.Format(Strings.PleaseEnter, Strings.UserName);
                IsErrorForProperName = true;
            }
            else
            {
                IsErrorForProperName = false;
            }
        }

        /// <summary>
        /// This method is used to validate the email field.
        /// </summary>
        private void ValidateEmail()
        {
            var email = User.UserId.Trim();
            if (email.IsNullOrEmpty())
            {
                EmailIdErrorText = string.Format(Strings.PleaseEnter, Strings.Email);
                IsErrorForProperEmail = true;
            }
            else if (!Regex.IsMatch(email, AppStrings.AllowedEmailPattern))
            {
                EmailIdErrorText = Strings.InvalidEmailId;
                IsErrorForProperEmail = true;
            }
            else
            {
                IsErrorForProperEmail = false;
            }
        }

        private void ValidatePhone()
        {
            var phone = GetUserPhoneNumber();
            if (BuiltInValidators.IsValidPhone10(phone))
            {
                ResetErrorForPhoneNumber();
            }
            else
            {
                if (!phone.IsNullOrEmpty())
                {
                    SetErrorForPhoneNumber(Strings.EnterValidPhoneNumber);
                }
            }
        }

        /// <summary>
        /// This method is used to validate the password field.
        /// </summary>
        /*private void ValidatePassword()
        {
            var password = Password.Trim();
            if (password.IsNullOrEmpty())
            {
                PasswordErrorText = Strings.PleaseEnterPassword;
                IsErrorForProperPassword = true;
                return;
            }

            bool hasUppercase = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneUppercase);
            bool hasLowercase = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneLowercase);
            bool hasDigit = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneDigit);
            bool hasSpecialCharacter = Regex.IsMatch(password, AppStrings.ContainsAtLeastOneSpecialCharacter);

            int numberOfConditionsMeet = Convert.ToInt32(hasUppercase) +
                                Convert.ToInt32(hasLowercase) +
                                Convert.ToInt32(hasDigit) +
                                Convert.ToInt32(hasSpecialCharacter);

            bool isPasswordNotValid = (password.Length < 12 || password.Length > 128)
                || (!Regex.IsMatch(password, AppStrings.NotAllowedThreeIdenticalCharactersInRow) || numberOfConditionsMeet < 3);

            if (isPasswordNotValid)
            {
                PasswordErrorText = Strings.PasswordValidationMsg;
                IsErrorForProperPassword = true;
            }
            else
            {
                IsErrorForProperPassword = false;
            }
        }*/

        /// <summary>
        /// This method is used to validate the role field.
        /// </summary>
        private void ValidateRole()
        {
            if (SelectedRoles.IsNullOrEmpty())
            {
                ErrorMsgForSelectionOfRole = string.Format(Strings.PleaseSelect, Strings.Role);
            }
            else
            {
                ErrorMsgForSelectionOfRole = string.Empty;
            }
        }

        /// <summary>
        /// This method is used to close the dialog when the cancel button is clicked.
        /// </summary>
        private async void OnClickOfCancel()
        {
            User = new();
            MudDialog.Cancel();
        }

        /// <summary>
        /// This method is used to show the password in the password field
        /// </summary>
        private void OnClickOfPasswordVisibility()
        {
            IsPasswordVisible = !IsPasswordVisible;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is used to get the adornment icon for the password field.
        /// </summary>
        /// <returns></returns>
        private string GetAdornmentIconForPassword()
        {
            return IsPasswordVisible ? Icons.Material.Outlined.Visibility : Icons.Material.Outlined.VisibilityOff;
        }

        /// <summary>
        /// This method is used to get the input type for the password field.
        /// </summary>
        /// <returns></returns>
        private InputType GetInputTypeForPassword()
        {
            return IsPasswordVisible ? InputType.Text : InputType.Password;
        }

        /// <summary>
        /// This method is used to get the adornment icon for the email field.
        /// </summary>
        /// <returns></returns>
        private string GetAdornmentIconForEmail()
        {
            return IsEmailFieldReadOnly ? (OldUser.UserId.IsNullOrEmpty() ? Icons.Material.Filled.Close : string.Empty) : string.Empty;
        }

        /// <summary>
        /// This method is used to get the adornment icon for the email field.
        /// </summary>
        private void OnClickOfAdornmentOfEmail()
        {
            IsEmailFieldReadOnly = false;
            User.UserId = string.Empty;
            User.PasswordSet = false;
            Password = string.Empty;
            IsPasswordVisible = false;
            ResetValidationFlags();
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is used to reset the validation flags for the fields.
        /// </summary>
        private void ResetValidationFlags()
        {
            IsErrorForProperName = false;
            IsErrorForProperEmail = false;
            //IsErrorForProperPassword = false;
            ErrorMsgForSelectionOfRole = string.Empty;
        }

        /// <summary>
        /// This method is used to get the input field text style for the email field.
        /// </summary>
        /// <returns></returns>
        private string GetInputFieldTextStyle()
        {
            return IsEmailFieldReadOnly ? $"color: {AppColors.DisabledTextColor}" : $"color: {AppColors.PrimaryGray}";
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

        private void ShowSnackbar(string message, Severity severity)
        {
            if (Snackbar != null)
            {
                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
                Snackbar.Add(message, severity);
                Snackbar.Configuration.ClearAfterNavigation = true;
            }
        }

        private async Task GetLocations()
        {
            await IsBusyFor(async () =>
            {
                var request = new LocationTreeRequest
                {
                    Embed = "detail"
                };

                var response = await TerminalData.DataApi.LocationTree(request, returnDetail: true);

                if (response is { IsError: true })
                {
                    await ShowDialog(title: Strings.Error,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                // Logged-in user locations
                AvailableLocations = response.Data?.ToList() ?? [];

                // Create lookup for quick access
                var availableLocationMap = AvailableLocations
                    .ToDictionary(x => x.LocationId);

                // Resolve selected locations
                SelectedLocations = (User.LocationInfo ?? [])
                    .Select(userLoc =>
                        availableLocationMap.TryGetValue(userLoc.LocationId, out var location)
                            ? location
                            : new LocationModel
                            {
                                LocationId = userLoc.LocationId,
                                Name = userLoc.Name
                            })
                    .ToList();

            });
        }
    }
}
