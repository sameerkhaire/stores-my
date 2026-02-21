using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreWeb.Components.UiFragments;
using StoreWeb.Components.Models;
using StoreWeb.Components.Services;
using Common.resources;
using Common.Models;
using System.Text.RegularExpressions;
using Microsoft.JSInterop;
using static MudBlazor.CategoryTypes;
using Common.models;
using Microsoft.AspNetCore.Components.Web;

namespace StoreWeb.Components.Pages
{
    public partial class AddButtonLayoutView
    {
        [Inject] public IDialogService DialogService { get; set; }
        private List<int> RowsAndColumnList = new List<int>() { 1,2,3,4,5,6,7,8,9,10 };

        private bool IsChangesAreSaved = true;
        private bool IsErrorForProperScreenId = false;
        private bool IsErrorForProperName = false;
        private bool IsErrorForProperDescription = false;
        private string ScreenIdValidationMessage = "";
        private string NameFieldValidationMessage = "";
        private string DescFieldValidationMessage = "";


        private bool IsFirstMobileScreenCompleted = false;


        private ButtonLayoutConfigurationModel ButtonLayoutConfigurationModel = new ButtonLayoutConfigurationModel()
        {
            ButtonLayoutName = "",
            Description = "",
            Actions = [0, 1],
            ShowImageOnButton = false,
            ShowPriceOnButton = false,
            ShowAdditionalInfoOnButton = false,
            ShowItemNameOnButton = false,
            ButtonLayoutScreensListing = ["MAIN"],
            ButtonLayoutScreens =
                [
                    new ButtonLayoutScreen()
                    {
                        Id = 100,
                        ScreenId = "MAIN",
                        CopyButtonsFrom = [],
                        Rows = 3,
                        Columns = 3,
                        ButtonGridDetails = []
                    }
                ],
        };

        MudForm form;

        public bool IsValidate { get; set; } = false;

        [Parameter] public bool IsValidateName { get; set; } = false;
        [Parameter] public bool IsValidateDesc { get; set; } = false;
        [Parameter] public string ErrorName { get; set; } = AppStrings.MSG_VALID_NAME;
        [Parameter] public string ErrorDescription { get; set; } = AppStrings.MSG_VALID_DESCRIPTION;
        string[] errors = { };

        private ButtonLayoutScreen _buttonLayoutScreen = new ButtonLayoutScreen();
        public ButtonLayoutScreen SelectedButtonLayoutScreen
        {
            get
            {
                return _buttonLayoutScreen;
            }
            set
            {
                _buttonLayoutScreen = value;
                _selectedRows = value.Rows;
                _selectedColumns = value.Columns;
                SelectedScreenToEdit = value.ScreenId;
                if (value.CopyButtonsFrom.Count > 0)
                {
                    SelectedButtonLayoutToCopyFrom = value.CopyButtonsFrom[0];
                }
                else
                {
                    SelectedButtonLayoutToCopyFrom = "";
                }
            }
        }

        private int selectedScreenLayoutPosition = 0;

        private string _selectedScreenToEdit = "";
        public string SelectedScreenToEdit
        {
            get
            {
                return _selectedScreenToEdit;
            }
            set
            {

                if (IsChangesAreSaved)
                {
                    var screenLayout = ButtonLayoutConfigurationModel?.ButtonLayoutScreens?.FirstOrDefault(screen => screen.ScreenId == value);
                    if (screenLayout != null)
                    {
                        selectedScreenLayoutPosition = ButtonLayoutConfigurationModel?.ButtonLayoutScreens?.IndexOf(screenLayout) ?? 0;
                        _buttonLayoutScreen = screenLayout;
                    }
                    _selectedScreenToEdit = value;
                    ScreenId = value;
                    CheckAndSetFieldDisabled();
                    InvokeAsync(StateHasChanged);
                }
                else
                {
                    ShowDialogForChangesNotSaved();
                }
            }
        }

        private string _selectedButtonLayoutToCopyFrom = "";
        public string SelectedButtonLayoutToCopyFrom
        {
            get
            {
                return _selectedButtonLayoutToCopyFrom;
            }
            set
            {
                _selectedButtonLayoutToCopyFrom = value;
            }
        }

        private int _selectedRows = 1;
        public string SelectedRows
        {
            get
            {
                return _selectedRows.ToString();
            }
            set
            {
                IsChangesAreSaved = false;
                _selectedRows = int.Parse(value);
                _buttonLayoutScreen.Rows = _selectedRows;
            }
        }

        private int _selectedColumns = 1;
        public string SelectedColumns
        {
            get
            {
                return _selectedColumns.ToString();
            }
            set
            {
                IsChangesAreSaved = false;
                _selectedColumns = int.Parse(value);
                _buttonLayoutScreen.Columns = _selectedColumns;
            }
        }


        private string _screenId = "";
        public string ScreenId
        {
            get
            {
                return _screenId;
            }
            set
            {
                _screenId = value;
            }
        }

        private List<string> _screenToEditListing = new();
        public List<string> ScreenToEditListing
        {
            get
            {
                return _screenToEditListing;
            }
            set
            {
                _screenToEditListing.Clear();
                value.ForEach(item => _screenToEditListing.Add(item));
            }
        }

        [Parameter, SupplyParameterFromQuery(Name = "buttonLayout")]
        public string ButtonLayout { get; set; }

        private ButtonLayoutListing oldData = new ButtonLayoutListing();


        protected override void OnInitialized()
        {
            base.OnInitialized();
            SetMainButtonLayoutScreenAsDefault();
            if (!string.IsNullOrEmpty(ButtonLayout))
            {

                oldData = System.Text.Json.JsonSerializer.Deserialize<ButtonLayoutListing>(ButtonLayout) ?? new ButtonLayoutListing(); ;
                if (oldData != null)
                {
                    ButtonLayoutConfigurationModel.ButtonLayoutName = oldData.ButtonLayoutName;
                    ButtonLayoutConfigurationModel.Description = oldData.Description;
                    ButtonLayoutConfigurationModel.ShowAdditionalInfoOnButton = oldData.ShowAdditionalInfoOnButton;
                    ButtonLayoutConfigurationModel.ShowPriceOnButton = oldData.ShowPriceOnButton;
                    ButtonLayoutConfigurationModel.ShowImageOnButton = oldData.ShowImageOnButton;
                    ButtonLayoutConfigurationModel.Actions = oldData.Actions;
                    ButtonLayoutConfigurationModel.ShowItemNameOnButton = oldData.ShowItemNameOnButton;
                    ButtonLayoutConfigurationModel.ShowAddButtonTextOnButton = oldData.ShowAddButtonTextOnButton;
                    ButtonLayoutConfigurationModel.Id = oldData.Id;
                }
            }
        }

        private void SetMainButtonLayoutScreenAsDefault()
        {
            ButtonLayoutScreen defaultSelectedScreen = GetMainLayoutScreen();
            SelectedButtonLayoutScreen = new ButtonLayoutScreen()
            {
                Id = defaultSelectedScreen.Id,
                ScreenId = defaultSelectedScreen.ScreenId,
                CopyButtonsFrom = defaultSelectedScreen.CopyButtonsFrom,
                Rows = defaultSelectedScreen.Rows,
                Columns = defaultSelectedScreen.Columns,
                ButtonGridDetails = defaultSelectedScreen.ButtonGridDetails
            };
            ScreenToEditListing = ButtonLayoutConfigurationModel?.ButtonLayoutScreensListing ?? [];
            
        }

        private ButtonLayoutScreen GetMainLayoutScreen()
        {
            var defaultScreen = GetDefaultLayoutScreen();
            return ButtonLayoutConfigurationModel.ButtonLayoutScreens?.FirstOrDefault(screen => screen.Id == 100) ?? defaultScreen;
        }

        private ButtonLayoutScreen GetDefaultLayoutScreen()
        {
            return new ButtonLayoutScreen()
            {
                Id = 100,
                ScreenId = "MAIN",
                CopyButtonsFrom = [],
                Rows = 3,
                Columns = 3,
                ButtonGridDetails = []  
            };
        }

        private bool IsValidInput(string input)
        {
            return Regex.IsMatch(input, AppStrings.AllowedSpecialCharacterPattern);
        }

        private bool CheckAndSetFieldDisabled()
        {
            return SelectedScreenToEdit == "MAIN";
        }

        private void OnClickOfContinueToScreenLayout()
        {
            IsErrorForProperName = false;
            IsErrorForProperDescription = false;
            Console.WriteLine("OnSaveLayout", "true");
            form?.Validate();
            Console.WriteLine("model" + ButtonLayoutConfigurationModel.ToString());
            if (ButtonLayoutConfigurationModel.ButtonLayoutName.Equals(string.Empty))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = AppStrings.MSG_ENTER_NAME;
            }
            if (!Regex.IsMatch(ButtonLayoutConfigurationModel.ButtonLayoutName, AppStrings.AllowedSpecialCharacterPattern))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = AppStrings.MSG_VALID_NAME;
            }
            if (!Regex.IsMatch(ButtonLayoutConfigurationModel.Description, AppStrings.AllowedSpecialCharacterPattern))
            {
                IsErrorForProperDescription = true;
                DescFieldValidationMessage = AppStrings.MSG_VALID_DESCRIPTION;
            }
            if (IsErrorForProperName || IsErrorForProperDescription)
            {
                return;
            }
            IsFirstMobileScreenCompleted = true;
        }

        private void OnClickOfUpdateBtn()
        {

            IsChangesAreSaved = true;
            bool isAllFieldsValid = true;
            if (ScreenId.Equals(string.Empty))
            {
                IsErrorForProperScreenId = true;
                ScreenIdValidationMessage = AppStrings.ScreenIdIsRequired;
                isAllFieldsValid = false;
            }
            if(!Regex.IsMatch(ScreenId, AppStrings.AllowedScreenIdCharacterPattern))
            {
                IsErrorForProperScreenId = true;
                ScreenIdValidationMessage = AppStrings.ScreenIdShallBeValid;
                isAllFieldsValid = false;
            }
            if (!isAllFieldsValid) 
            {
                return;
            }
            if (SelectedScreenToEdit != "MAIN") 
            {
                IsErrorForProperScreenId = false;
                _screenToEditListing.Remove(SelectedScreenToEdit);
                _screenToEditListing.Add(ScreenId);
                SelectedButtonLayoutScreen.ScreenId = ScreenId;
                SelectedScreenToEdit = ScreenId;
            }
            IsChangesAreSaved = false;
        }

        private async void OnClickOfDeleteButton()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, AppStrings.DeleteScreenConfirmationTxt },
                { dialog => dialog.PositiveBtnTxt, AppStrings.Delete },
                { dialog => dialog.NegativeBtnTxt, AppStrings.Cancel},
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, AppStrings.DeleteScreenDialogTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                IsChangesAreSaved = true;
                if (SelectedButtonLayoutScreen.Id != 100)
                {
                    ButtonLayoutConfigurationModel?.ButtonLayoutScreens?.Remove(SelectedButtonLayoutScreen);
                    _screenToEditListing.Remove(SelectedScreenToEdit);
                    SelectedScreenToEdit = ButtonLayoutConfigurationModel?.ButtonLayoutScreens![0].ScreenId ?? "";
                    SetMainButtonLayoutScreenAsDefault();
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        private void OnClickOfAddNewScreenButton()
        {
            if (IsChangesAreSaved)
            {
                SelectedButtonLayoutScreen = new ButtonLayoutScreen()
                {
                    Id = (int)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000),
                    ScreenId = "New Screen",
                    CopyButtonsFrom = GetCopyFromLayoutScreenList(),
                    Rows = 3,
                    Columns = 3,
                    ButtonGridDetails = []
                };
                InvokeAsync(StateHasChanged);
                _screenToEditListing.Add(SelectedButtonLayoutScreen.ScreenId);
            }
            else
            {
                ShowDialogForChangesNotSaved();
            }
            IsChangesAreSaved = false;
        }

        private void OnClickOfUpdateButtonLayout()
        {
            
        }

        private async void OnClickOfScreenLayoutCancelButton()
        {
            if (IsChangesAreSaved)
            {
                SetMainButtonLayoutScreenAsDefault();
            }
            else
            {
                var parameters = new DialogParameters<StoreGeneralDialog>
                {
                    { dialog => dialog.DialogTitle, AppStrings.ResetScreenDialogTitle},
                    { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                    { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                    { dialog => dialog.NegativeBtnTxt, AppStrings.ResetLayoutBtnText },
                    { dialog => dialog.Color, Color.Error },
                    { dialog => dialog.IsShowNegativeButton, true},
                    { dialog => dialog.VariantData, Variant.Text}
                };

                var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

                var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

                var result = await dialog.Result;

                if (result != null && result.Canceled)
                {
                    IsChangesAreSaved = true;
                    if(SelectedButtonLayoutScreen.Id == 100)
                    {
                        SelectedButtonLayoutScreen = GetDefaultLayoutScreen();
                        var mainLayout = ButtonLayoutConfigurationModel.ButtonLayoutScreens.FirstOrDefault(x => x.Id == 100);
                        if(mainLayout != null)
                        {
                            ButtonLayoutConfigurationModel.ButtonLayoutScreens.Remove(mainLayout);
                            ButtonLayoutConfigurationModel.ButtonLayoutScreens.Add(GetDefaultLayoutScreen());
                        }
                        
                        Console.WriteLine(ButtonLayoutConfigurationModel);
                        await InvokeAsync(StateHasChanged);
                    }
                    else
                    {
                        SetMainButtonLayoutScreenAsDefault();
                    }
                }
            }
        }

        private void OnClickOfCopyButton()
        {
            IsChangesAreSaved = false;
        }

        private void OnSaveLayout()
        {
            IsErrorForProperName = false;
            IsErrorForProperDescription = false;
            Console.WriteLine("OnSaveLayout", "true");
            form?.Validate();
            Console.WriteLine("model" + ButtonLayoutConfigurationModel.ToString());
            if (ButtonLayoutConfigurationModel.ButtonLayoutName.Equals(string.Empty))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = AppStrings.MSG_ENTER_NAME;
            }
            if(!Regex.IsMatch(ButtonLayoutConfigurationModel.ButtonLayoutName, AppStrings.AllowedSpecialCharacterPattern))
            {
                IsErrorForProperName = true;
                NameFieldValidationMessage = AppStrings.MSG_VALID_NAME;
            }
            if(!Regex.IsMatch(ButtonLayoutConfigurationModel.Description, AppStrings.AllowedSpecialCharacterPattern))
            {
                IsErrorForProperDescription = true;
                DescFieldValidationMessage = AppStrings.MSG_VALID_DESCRIPTION;
            }
            if(IsErrorForProperName || IsErrorForProperDescription)
            {
                return;
            }
            var serializedText = System.Text.Json.JsonSerializer.Serialize(ButtonLayoutConfigurationModel);
            navigationManager.NavigateTo($"/buttonlistinglayout?buttonLayout={serializedText}");
            
        }
        private async void Cancel()
        {
            if (ButtonLayoutConfigurationModel.Id == 0 && (!string.IsNullOrEmpty(ButtonLayoutConfigurationModel.ButtonLayoutName) || !string.IsNullOrEmpty(ButtonLayoutConfigurationModel.Description) ||
                ButtonLayoutConfigurationModel.ShowImageOnButton || ButtonLayoutConfigurationModel.ShowPriceOnButton || ButtonLayoutConfigurationModel.ShowItemNameOnButton || ButtonLayoutConfigurationModel.ShowAdditionalInfoOnButton || ButtonLayoutConfigurationModel.ShowAddButtonTextOnButton))
            {
                ShowCancelDialog();
            }
            else if (ButtonLayoutConfigurationModel.Id > 0 && (IsThereAnyChangeInOldData()))
            {
                ShowCancelDialog();
            }
            else if (!IsChangesAreSaved)
            {
                ShowCancelDialog();
            }
            else
            {
                //  navigationManager.NavigateTo("/buttonlistinglayout");
                await jsRunTime.InvokeVoidAsync("history.back");
            }
        }

        private bool IsThereAnyChangeInOldData()
        {
            return (!ButtonLayoutConfigurationModel.ButtonLayoutName.Equals(oldData.ButtonLayoutName) ||
                        !ButtonLayoutConfigurationModel.Description.Equals(oldData.Description) ||
                        !ButtonLayoutConfigurationModel.ShowAdditionalInfoOnButton.Equals(oldData.ShowAdditionalInfoOnButton) ||
                        !ButtonLayoutConfigurationModel.ShowPriceOnButton.Equals(oldData.ShowPriceOnButton) ||
                        !ButtonLayoutConfigurationModel.ShowImageOnButton.Equals(oldData.ShowImageOnButton) ||
                        !ButtonLayoutConfigurationModel.Actions.Equals(oldData.Actions) ||
                        !ButtonLayoutConfigurationModel.ShowItemNameOnButton.Equals(oldData.ShowItemNameOnButton) ||
                        !ButtonLayoutConfigurationModel.ShowAddButtonTextOnButton.Equals(oldData.ShowAddButtonTextOnButton));
        }

        private async void ShowCancelDialog()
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

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await confirmationDialog.Result;

            if (result != null && result.Canceled)
            {
                confirmationDialog.Close();  
                navigationManager.NavigateTo("/buttonlistinglayout");
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        private async void ShowDialogForChangesNotSaved()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
                {
                    { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                    { dialog => dialog.ContentText, AppStrings.ChangesNotSavedMsg },
                    { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                    { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges },
                    { dialog => dialog.Color, Color.Error },
                    { dialog => dialog.IsShowNegativeButton, true},
                    { dialog => dialog.VariantData, Variant.Text}
                };

            var options = new DialogOptions() { CloseButton = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "background-blur-class" };

            var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, options);

            var result = await dialog.Result;

            if (result != null && result.Canceled)
            {
                IsChangesAreSaved = true;
                if (SelectedButtonLayoutScreen.Id == 100)
                {
                    SelectedButtonLayoutScreen = GetDefaultLayoutScreen();
                    var mainLayout = ButtonLayoutConfigurationModel.ButtonLayoutScreens.FirstOrDefault(x => x.Id == 100);
                    if (mainLayout != null)
                    {
                        ButtonLayoutConfigurationModel.ButtonLayoutScreens.Remove(mainLayout);
                        ButtonLayoutConfigurationModel.ButtonLayoutScreens.Add(GetDefaultLayoutScreen());
                    }

                    Console.WriteLine(ButtonLayoutConfigurationModel);
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    SetMainButtonLayoutScreenAsDefault();
                }
            }
        }

        private List<string> GetCopyFromLayoutScreenList()
        {
            var list = new List<string>();
            ButtonLayoutConfigurationModel.ButtonLayoutScreens.ForEach(screen => list.Add(screen.ScreenId));
            return list;
        }

        //Below method is important to check the data difference...
        private bool IsGoodToChangeCurrentButtonScreenLayout()
        {
            bool IsGoodToAddNewScreen = false;
            var selectedButtonLayoutScreenFromList = ButtonLayoutConfigurationModel.ButtonLayoutScreens.FirstOrDefault(screen => screen.Id == SelectedButtonLayoutScreen.Id);

            if (selectedButtonLayoutScreenFromList != null)
            {
                bool IsGridDetailsMatched = AreButtonGridDetailsEqual(selectedButtonLayoutScreenFromList, SelectedButtonLayoutScreen);
                bool IsBasicDetailsMatched = ButtonLayoutConfigurationModel.ButtonLayoutScreens.Any(screen =>
                    screen.Id == SelectedButtonLayoutScreen.Id &&
                    screen.ScreenId == SelectedButtonLayoutScreen.ScreenId &&
                    screen.Rows == SelectedButtonLayoutScreen.Rows &&
                    screen.Columns == SelectedButtonLayoutScreen.Columns
                );

                IsGoodToAddNewScreen = IsGridDetailsMatched && IsBasicDetailsMatched;
            }
            else
            {
                IsGoodToAddNewScreen = false;
            }
            return IsGoodToAddNewScreen;
        }

        private int _count = 0;
        public int Count
        {
            get
            {
                _count++;
                return _count ;
            }
            set
            {

            }
        }

        private void ItemUpdated(MudItemDropInfo<DropItem> dropItem)
        {
            var item = _items.FirstOrDefault(x => x.Identifier == dropItem.DropzoneIdentifier);
            if (item != null)
            {
                var index = _items.IndexOf(item);
                _items[index].Identifier = dropItem.Item.Identifier.ToString();
            }
            dropItem.Item.Identifier = dropItem.DropzoneIdentifier;
        }

        private List<DropItem> _items = new()
        {
            new DropItem(){ Name = "Or me!", Identifier = "1", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "2", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "3", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "4", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "5", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "6", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "7", Position = 1 },
            new DropItem(){ Name = "Or me!", Identifier = "8", Position = 1 },
            new DropItem(){ Name = "Drag me!", Identifier = "9", Position = 1 },
        };

        private string ObtainIdentifier(int row, int col)
        {
            var identifier = row + " " + col;
            return identifier;
        }

        public class DropItem
        {
            public string Name { get; init; }
            public string Identifier { get; set; }
            public int Position { get; set; }
        }

        public async void ShowDialogOfButtonConfigs()
        {
            DefaultButtonConfiguration dummyDefaultConfigs = GetDummyDefaultConfigs();

            var parameters = new DialogParameters<ButtonDesignerDialog>
            {
                { dialog => dialog.DefaultButtonConfiguration, dummyDefaultConfigs },
            };

            var options = new DialogOptions() { BackdropClick = false, CloseButton = true, NoHeader = true, MaxWidth = MaxWidth.Small, CloseOnEscapeKey = true, FullWidth = true, BackgroundClass = "my-custom-class" };

            var dialog = await DialogService.ShowAsync<ButtonDesignerDialog>("Dialog", parameters, options);

            var result = await dialog.Result;

            if (result != null && !result.Canceled)
            {
                var returnedResult = await dialog.GetReturnValueAsync<ButtonGridDetail>();
                if (returnedResult!=null)
                {
                    SelectedButtonLayoutScreen.ButtonGridDetails.Add(returnedResult);
                }
                IsChangesAreSaved = false;
            }
        }

         private string getItemIdentifier(int row, int col)
        {
            return row.ToString() + "_" + col.ToString();
        }

        private DefaultButtonConfiguration GetDummyDefaultConfigs()
        {
            return new DefaultButtonConfiguration()
            {
                ButtonConfigDefaultValues = new List<ButtonConfigDefaultValue>() 
                {
                    new ButtonConfigDefaultValue()
                    {
                        ButtonType = 0,
                        ButtonTypeName = "Item",
                        NavigationName = "",
                        ActionName = "",
                        NavigationTarget = new(),
                        ItemCategories = new List<ItemCategory>()
                        {
                            new ItemCategory()
                            {
                                Id = 111,
                                Title = "Concessions",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 56433,
                                        Label = "Concessions 1",
                                        Price = 45.3
                                    },
                                    new Content()
                                    {
                                        Id = 56473,
                                        Label = "Concessions 2",
                                        Price = 75.3
                                    },
                                    new Content()
                                    {
                                        Id = 56475,
                                        Label = "Concessions 3",
                                        Price = 35.3
                                    }
                                }
                            },
                            new ItemCategory()
                            {
                                Id = 222,
                                Title = "Lunch",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 5433,
                                        Label = "Lunch 1",
                                        Price = 47.3
                                    },
                                    new Content()
                                    {
                                        Id = 5473,
                                        Label = "Lunch 2",
                                        Price = 72.3
                                    },
                                    new Content()
                                    {
                                        Id = 5645,
                                        Label = "Lunch 3",
                                        Price = 38.3
                                    }
                                }
                            },
                            new ItemCategory()
                            {
                                Id = 333,
                                Title = "Fees",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 533,
                                        Label = "Fees 1",
                                        Price = 40.3
                                    },
                                    new Content()
                                    {
                                        Id = 543,
                                        Label = "Fees 2",
                                        Price = 20.3
                                    },
                                    new Content()
                                    {
                                        Id = 545,
                                        Label = "Fees 3",
                                        Price = 30.3
                                    }
                                }
                            },
                            new ItemCategory()
                            {
                                Id = 444,
                                Title = "Events",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 433,
                                        Label = "Events 1",
                                        Price = 44.3
                                    },
                                    new Content()
                                    {
                                        Id = 443,
                                        Label = "Events 2",
                                        Price = 27.3
                                    },
                                    new Content()
                                    {
                                        Id = 845,
                                        Label = "Events 3",
                                        Price = 36.3
                                    }
                                }
                            },
                        },
                        AddonsItemCategories = new List<AddonsItemCategory>()
                        {
                            new AddonsItemCategory()
                            {
                                Id = 555,
                                Title = "Addons Concessions",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 9090,
                                        Label = "Addons Concessions 1",
                                        Price = 4.3
                                    },
                                    new Content()
                                    {
                                        Id = 9876,
                                        Label = "Addons Concessions 2",
                                        Price = 7.3
                                    },
                                    new Content()
                                    {
                                        Id = 9058,
                                        Label = "Addons Concessions 3",
                                        Price = 3.3
                                    }
                                }
                            },
                            new AddonsItemCategory()
                            {
                                Id = 666,
                                Title = "Addons Lunch",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 2637,
                                        Label = "Addons Lunch 1",
                                        Price = 7.4
                                    },
                                    new Content()
                                    {
                                        Id = 1882,
                                        Label = "Addons Lunch 2",
                                        Price = 7.3
                                    },
                                    new Content()
                                    {
                                        Id = 4434,
                                        Label = "Addons Lunch 3",
                                        Price = 8.8
                                    }
                                }
                            },
                            new AddonsItemCategory()
                            {
                                Id = 777,
                                Title = "Addons Fees",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 920,
                                        Label = "Addons Fees 1",
                                        Price = 40.3
                                    },
                                    new Content()
                                    {
                                        Id = 420,
                                        Label = "Addons Fees 2",
                                        Price = 20.3
                                    },
                                    new Content()
                                    {
                                        Id = 545,
                                        Label = "Addons Fees 3",
                                        Price = 30.3
                                    }
                                }
                            },
                            new AddonsItemCategory()
                            {
                                Id = 888,
                                Title = "Addons Events",
                                Contents = new List<Content>()
                                {
                                    new Content()
                                    {
                                        Id = 865,
                                        Label = "Addons Events 1",
                                        Price = 4.3
                                    },
                                    new Content()
                                    {
                                        Id = 336,
                                        Label = "Addons Events 2",
                                        Price = 7.3
                                    },
                                    new Content()
                                    {
                                        Id = 747,
                                        Label = "Addons Events 3",
                                        Price = 6.3
                                    }
                                }
                            },
                        }
                    },
                    new ButtonConfigDefaultValue()
                    {
                        ButtonType = 1,
                        ButtonTypeName = "Navigation",
                        NavigationName = "",
                        ActionName = "",
                        NavigationTarget = new List<NavigationTarget>()
                        {
                            new NavigationTarget()
                            {
                                Id = 1090,
                                Label = "MAIN"
                            }
                        },
                        ItemCategories = new(),
                        AddonsItemCategories = new()
                    },
                    new ButtonConfigDefaultValue()
                    {
                        ButtonType = 2,
                        ButtonTypeName = "Action",
                        NavigationName = "",
                        ActionName = "",
                        NavigationTarget = new(),
                        ItemCategories = new(),
                        AddonsItemCategories = new()
                    }
                },
                ButtonColors = new List<ButtonColor>()
                {
                    new ButtonColor()
                    {
                        ColorName = "Amber",
                        ColorCode = "#FFBF00"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Aqua",
                        ColorCode = "#00FFFF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Beige",
                        ColorCode = "#F5F5DC"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Black",
                        ColorCode = "#000000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Blue",
                        ColorCode = "#0000FF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Bronze",
                        ColorCode = "#CD7F32"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Brown",
                        ColorCode = "#964B00"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Burgundy",
                        ColorCode = "#800020"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Charcoal",
                        ColorCode = "#36454F"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Coral",
                        ColorCode = "#FF7F50"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Cyan",
                        ColorCode = "#00FFFF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Emerald",
                        ColorCode = "#50C878"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Fuchsia",
                        ColorCode = "#FF00FF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Gold",
                        ColorCode = "#FFD700"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Gray",
                        ColorCode = "#808080"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Green",
                        ColorCode = "#00FF00"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Indigo",
                        ColorCode = "#4B0082"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Ivory",
                        ColorCode = "#FFFFF0"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Lavender",
                        ColorCode = "#E6E6FA"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Magenta",
                        ColorCode = "#FD3DB5"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Maroon",
                        ColorCode = "#800000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Navy",
                        ColorCode = "#000080"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Olive",
                        ColorCode = "#808000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Orange",
                        ColorCode = "#FFA500"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Pink",
                        ColorCode = "#FFC0CB"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Purple",
                        ColorCode = "#A020F0"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Red",
                        ColorCode = "#FF0000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Silver",
                        ColorCode = "#C0C0C0"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Teal",
                        ColorCode = "#008080"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Turquoise",
                        ColorCode = "#30D5C8"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Violet",
                        ColorCode = "#8F00FF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "White",
                        ColorCode = "#FFFFFF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Yellow",
                        ColorCode = "#FFFF00"
                    },
                },
                TextColors = new List<ButtonColor>()
                {
                    new ButtonColor()
                    {
                        ColorName = "Amber",
                        ColorCode = "#FFBF00"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Aqua",
                        ColorCode = "#00FFFF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Beige",
                        ColorCode = "#F5F5DC"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Black",
                        ColorCode = "#000000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Blue",
                        ColorCode = "#0000FF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Bronze",
                        ColorCode = "#CD7F32"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Brown",
                        ColorCode = "#964B00"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Burgundy",
                        ColorCode = "#800020"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Charcoal",
                        ColorCode = "#36454F"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Coral",
                        ColorCode = "#FF7F50"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Cyan",
                        ColorCode = "#00FFFF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Emerald",
                        ColorCode = "#50C878"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Fuchsia",
                        ColorCode = "#FF00FF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Gold",
                        ColorCode = "#FFD700"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Gray",
                        ColorCode = "#808080"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Green",
                        ColorCode = "#00FF00"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Indigo",
                        ColorCode = "#4B0082"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Ivory",
                        ColorCode = "#FFFFF0"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Lavender",
                        ColorCode = "#E6E6FA"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Magenta",
                        ColorCode = "#FD3DB5"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Maroon",
                        ColorCode = "#800000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Navy",
                        ColorCode = "#000080"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Olive",
                        ColorCode = "#808000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Orange",
                        ColorCode = "#FFA500"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Pink",
                        ColorCode = "#FFC0CB"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Purple",
                        ColorCode = "#A020F0"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Red",
                        ColorCode = "#FF0000"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Silver",
                        ColorCode = "#C0C0C0"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Teal",
                        ColorCode = "#008080"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Turquoise",
                        ColorCode = "#30D5C8"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Violet",
                        ColorCode = "#8F00FF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "White",
                        ColorCode = "#FFFFFF"
                    },
                    new ButtonColor()
                    {
                        ColorName = "Yellow",
                        ColorCode = "#FFFF00"
                    },
                }
            };
        }

        public static bool AreButtonGridDetailsEqual(ButtonLayoutScreen screenInListing, ButtonLayoutScreen selectedScreen)
        {
            if (screenInListing.ButtonGridDetails.Count != selectedScreen.ButtonGridDetails.Count)
                return false;



            for (int i = 0; i < screenInListing.ButtonGridDetails.Count; i++)
            {
                var screenInListingDetail = screenInListing.ButtonGridDetails[i];
                var selectedScreenDetail = selectedScreen.ButtonGridDetails[i];

                if (screenInListingDetail.ButtonType != selectedScreenDetail.ButtonType ||
                    screenInListingDetail.ItemCategory != selectedScreenDetail.ItemCategory ||
                    screenInListingDetail.Item != selectedScreenDetail.Item ||
                    screenInListingDetail.ButtonColor != selectedScreenDetail.ButtonColor ||
                    screenInListingDetail.TextColor != selectedScreenDetail.TextColor ||
                    screenInListingDetail.NavigationTarget != selectedScreenDetail.NavigationTarget ||
                    screenInListingDetail.NavigationName != selectedScreenDetail.NavigationName ||
                    screenInListingDetail.ActionName != selectedScreenDetail.ActionName ||
                    screenInListingDetail.RowPosition != selectedScreenDetail.RowPosition ||
                    screenInListingDetail.ColumnPosition != selectedScreenDetail.ColumnPosition)
                {
                    return false; 
                }

                if (screenInListingDetail.Addons != null && selectedScreenDetail.Addons != null)
                {
                    if (screenInListingDetail.Addons.Count != selectedScreenDetail.Addons.Count)
                        return false;

                    for (int j = 0; j < screenInListingDetail.Addons.Count; j++)
                    {
                        var addon1 = screenInListingDetail.Addons[j];
                        var addon2 = selectedScreenDetail.Addons[j];

                        if (addon1.AddonsCategory != addon2.AddonsCategory ||
                            addon1.AddonItem != addon2.AddonItem ||
                            addon1.AddonsPrice != addon2.AddonsPrice)
                        {
                            return false;
                        }
                    }
                }
                else if (screenInListingDetail.Addons != null || selectedScreenDetail.Addons != null)
                {
                    return false; 
                }
            }
            return true; 
        }


    }
}
