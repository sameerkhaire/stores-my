using Common.Utility.Models;
using Common.Utility.Models.GeneralModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreInterface.Models.Color;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.ButtonLayoutFeature
{
    public partial class ButtonConfigModifyButtonDialog
    {
        [Inject] public IDialogService DialogService { get; set; }

        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        /// <summary>
        /// This param contains the basic required data for the assign items dialog
        /// as well as for the modify button dialog.
        /// 
        /// this param will have category and its repective items listed down in it.
        /// This param will not update with any user interaction as this will only showcase
        /// </summary>
        private DefaultButtonConfiguration defaultBtnConfig = new DefaultButtonConfiguration();
        [Parameter]
        public DefaultButtonConfiguration DefaultButtonConfig
        {
            get
            {
                return defaultBtnConfig;
            }
            set
            {
                defaultBtnConfig = value;
            }
        }

        /// <summary>
        /// This is param contains the list of selected buttons which are chosen at the 
        /// bulk configuration screen=.
        /// 
        /// the same content is passed in this dialog to make changes in to.
        /// </summary>
        [Parameter]
        public List<ButtonConfigModel> SelectedButtonsList { get; set; } = new();

        /// <summary>
        /// This param is bound to the UI of Button Color field.
        /// This param will not only show the name of the color but also show the hint to user in square box.
        /// </summary>
        private ColorModel _selectedButtonColor = new ColorModel() { Name = string.Empty, Value = string.Empty };
        public ColorModel SelectedButtonColor
        {
            get
            {
                return _selectedButtonColor;
            }
            set
            {
                _selectedButtonColor = value;
            }
        }

        /// <summary>
        /// This param is bound to the UI of Text Color field.
        /// This param will not only show the name of the color but also show the hint to user in square box.
        /// </summary>
        private ColorModel _selectedTextColor = new ColorModel() { Name = string.Empty, Value = string.Empty };
        public ColorModel SelectedTextColor
        {
            get
            {
                return _selectedTextColor;
            }
            set
            {
                _selectedTextColor = value;
            }
        }

        /// <summary>
        /// This param contains the selected show on button configs from the field.
        /// </summary>
        private string _selectedShowOnButtons = string.Empty;
        private string SelectedShowOnButtons
        {
            get => _selectedShowOnButtons;
            set
            {
                _selectedShowOnButtons = value;
            }
        }

        /// <summary>
        /// This param contains the multi selected show on button options from multi selection view.
        /// 
        /// This param is process based on unselection or selection of fields from the dropdown.
        /// It is bound in UI with field of Show on button.
        /// </summary>
        private IEnumerable<string> _selectedShowOnButtonOptions = new HashSet<string>();
        private IEnumerable<string> SelectedShowOnButtonOptions
        {
            get => _selectedShowOnButtonOptions;
            set
            {
                _selectedShowOnButtonOptions = value;
            }
        }

        /// <summary>
        /// This param contains the list of Show on button values.
        /// 
        /// It is bound with the multi selection field to show the list of items
        /// when dropdown is shown.
        /// </summary>
        private List<ShowOnButtonModel> ShowOnButtonList = new List<ShowOnButtonModel>();
        
        /// <summary>
         /// This param is bound with the validation of the field and will be updated
         /// based on required validations for the category
         /// </summary>
        private bool IsErrorToSelectShowOnButton = false;

        protected override void OnInitialized()
        {
            SetShowOnButtonData();
            SelectedButtonColor = DefaultButtonConfig.DefaultButtonColor;
            SelectedTextColor = DefaultButtonConfig.DefaultTextColor;
            _selectedShowOnButtonOptions = [
                ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.ItemName)?.Title ?? string.Empty,
                ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.Image)?.Title ?? string.Empty,
                ShowOnButtonList.First(item => item.Id == (int)ShowOnButtonEnum.Price)?.Title ?? string.Empty,
            ];
            base.OnInitialized();
        }

        /// <summary>
        /// This method sets the data in the ShowOnButtonList as this list is being used
        /// in the UI for showing the list of options under Show on button field.
        /// 
        /// List contains models where each model has two fields id and title.
        /// </summary>
        private void SetShowOnButtonData() 
        { 
            ShowOnButtonList.Clear();
            ShowOnButtonList = 
            [
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.ItemName,
                    Title = Strings.ShowItemNameButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.Image,
                    Title = Strings.ShowImageButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.Price,
                    Title = Strings.ShowPriceButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.AdditionalInfo,
                    Title = Strings.ShowAdditionalInfoButton
                },
                new ShowOnButtonModel
                {
                    Id = (int)ShowOnButtonEnum.AddButton,
                    Title = Strings.ShowAddButton
                },
            ];
            
        }

        /// <summary>
        /// This method shows the information related to the show on button function.
        /// 
        /// For the description and detail to show the user for Show on button, this 
        /// dialog is used.
        /// 
        /// This will be called from the info icon present in the field Show on Button.
        /// </summary>
        /// <param name="title">
        /// Title of the dialog
        /// </param>
        /// <param name="text">
        /// Dialog information text
        /// </param>
        /// <param name="posBtn">
        /// Positive button text
        /// </param>
        /// <param name="negBtn">
        /// Negative button text.
        /// </param>
        /// <returns></returns>
        private async Task ShowAdditionalInfoTip(string title, string text, string posBtn, string negBtn)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.ContentText, text },
                { dialog => dialog.PositiveBtnTxt, posBtn},
                { dialog => dialog.NegativeBtnTxt, negBtn },
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, false},
                { dialog => dialog.VariantData, Variant.Text}
            };
            var dialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await dialog.Result;
            if (result != null)
            {
                dialog.Close();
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

        /// <summary>
        /// This method will arange the selected button list data in the increasing 
        /// order as it is important to assign the selected items in the same order
        /// visible buttons which are selected. 
        /// 
        /// Here, the order in which buttons are selected is not considered instead,
        /// after selection, buttons list will traverse in identifier's increasing 
        /// order. and will assign the data later on.
        /// </summary>
        private void ArrangeSelectedButtonInOrder()
        {
            SelectedButtonsList = SelectedButtonsList.Where(item => !string.IsNullOrEmpty(item.Id)).ToList();
        }

        /// <summary>
        /// This method is being called from the UI upon click of the Save button of the dialog.
        /// 
        /// This method will check for the validation like any of the one item i.e. Item name,
        /// price, or Image must be selected.
        /// 
        /// This method will also filter the selected button grids for non assigned items, reorders 
        /// them and modifies the data.
        /// 
        /// From here, data will be returned back to the calling screen.
        /// </summary>
        private void OnClickOfSaveModifyButton()
        {
            var IsItemNameSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.ItemName)?.Title);
            var IsPriceSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Price)?.Title);
            var IsImageSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.Image)?.Title);
            var IsAdditionalInfoSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.AdditionalInfo)?.Title);
            var IsAddButtonSelected = SelectedShowOnButtonOptions.Any(item => item == ShowOnButtonList.FirstOrDefault(onButton => onButton.Id == (int)ShowOnButtonEnum.AddButton)?.Title);

            if (IsItemNameSelected || IsPriceSelected || IsImageSelected)
            {
                IsErrorToSelectShowOnButton = false;
                ArrangeSelectedButtonInOrder();
                SelectedButtonsList.ForEach(button => 
                {
                    // button.Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
                    button.ButtonColor = SelectedButtonColor;
                    button.TextColor = SelectedTextColor;
                    button.ShowItemNameOnButton = (button.Type != (int)ButtonTypeEnum.Item)
                        ? true
                        : IsItemNameSelected;
                    button.ShowPriceOnButton = IsPriceSelected;
                    button.ShowImageOnButton = IsImageSelected;
                    button.ShowAdditionalInfoOnButton = IsAdditionalInfoSelected;
                    button.ShowAddButtonTextOnButton = IsAddButtonSelected;
                });
                MudDialog.Close(SelectedButtonsList);
            }
            else
            {
                IsErrorToSelectShowOnButton = true;
            }
        }

        /// <summary>
        /// This method is being called from the UI through Cancel button.
        /// 
        /// This method will simpley close the dialog.
        /// </summary>
        private void OnClickOfCancelModifyButton()
        {
            MudDialog.Close();
        }
    }
}
