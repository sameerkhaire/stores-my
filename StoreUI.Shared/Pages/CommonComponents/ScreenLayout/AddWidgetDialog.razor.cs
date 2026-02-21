using Common.Utility.Models.ScreenLayoutModels;
using Common.Utility.Models.SessionStorage;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using MudExRichTextEditor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Color;
using StoreInterface.Models.Image;
using StoreInterface.Models.Screen;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.CommonComponents.SharableImageLibrary;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.RegularExpressions;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace StoreUI.Pages.Pages.CommonComponents.ScreenLayout
{
    /// <summary>
    /// 
    /// This is a dialog class.
    /// 
    /// This class will act as multiple dialog for all types of the widget. 
    /// Based on the type of enum passed in the class, dialog will represent
    /// the respective types of the fields and also will act as different bindings.
    /// 
    /// Enums passed in this class is based on the types of widgets available in the 
    /// widget listing in side sheet in ManageScreenLayout section.
    /// 
    /// For Reference Enums are as follows:
    /// 
    /// None = 0,
    /// Cart = 1,
    /// Drawers = 2,
    /// Header = 3,
    /// ItemList = 4,
    /// LastTransactions = 5,
    /// PageNavigation = 6,
    /// Reports = 7,
    /// Switch = 8,
    /// Text = 9,
    /// 
    /// For Each type, UI and its bindings will be different.
    /// 
    /// </summary>
    public partial class AddWidgetDialog
    {
        [Inject] public IDialogService? DialogService { get; set; }

        [Inject] public IAppStorageService? SessionStorageService { get; set; }

        [Parameter]
        public bool FromDashboard { get; set; }

        public int MaxSelectableImages = 1;

        private LayoutSwitchModel? _layoutSwitchModel = new LayoutSwitchModel();
        /// <summary>
        /// This will be used for the Layout Switch Widget to show the colors in dropdown
        /// </summary>
        List<ColorModel>? ColorModels;
        /// <summary>
        /// This will be used for the Layout Switch Widget to show the font sizes in dropdown
        /// </summary>
        List<string>? FontSizes;


        /// <summary>
        /// This will be used in LayoutSwitchWidget to show the background color, font color and font size.
        /// </summary>
        [Parameter]
        public LayoutSwitchModel? SelectedLayoutSwitchModel
        {
            get
            {
                return _layoutSwitchModel;
            }
            set
            {
                if (value != _layoutSwitchModel)
                {
                    _layoutSwitchModel = value;
                }
            }
        }

        /// <summary>
        /// 
        /// This parameter will contain all the default values required for
        /// each type of dialog which this will represent.
        /// 
        /// Default values for dialog and some prefix values such as font sizes
        /// i.e. 12px to 48px, button layout screen which needs to be feed in the 
        /// dropdown dialog will come through this object.
        /// 
        /// </summary>
        [Parameter]
        public AddWidgetModel AddWidgetData { get; set; } = new AddWidgetModel();
        
        /// <summary>
        /// 
        /// MudDialog instance for Dialog control.
        /// 
        /// It is used to either discard the dialog or send the data back to the calling
        /// razor component.
        /// 
        /// </summary>
        [CascadingParameter]
        private MudDialogInstance? MudDialog { get; set; }
        
        /// <summary>
        /// 
        /// This model contains the either default values of each type of dialog content.
        /// or contains the preset data (configured data) of widget.
        /// 
        /// This data will be set in the dialog immitating edit flow.
        /// 
        /// Upon save action, all the set data will be set in this object and return back
        /// to the calling razor component.
        /// 
        /// </summary>
        [Parameter]
        public ScreenLayoutDetailsModel? ScreenLayoutDetailsModelInfo { get; set; } = new();

        /// <summary>
        /// This parameter contains the dashboard layout id which is associated with [ScreenLayoutDetailsModel]
        /// </summary>
        [Parameter, Required]
        public string DashboardLayoutIdWithDeviceType { get; set; } = string.Empty;

        /// <summary>
        /// 
        /// SECTION: CART
        /// 
        /// This param is for Cart type dialog.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private Cart SelectedCartData { get; set; } = new Cart();
        
        /// <summary>
        /// 
        /// SECTION: HEADER
        /// 
        /// This param is for Header type dialog.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private Header selectedHeaderValues = new Header();
        public Header SelectedHeaderValues
        {
            get
            {
                return selectedHeaderValues;
            }
            set
            {
                selectedHeaderValues = value;
            }
        }
        
        /// <summary>
        /// 
        /// SECTION: ITEM LIST
        /// 
        /// This param is for ItemList type dialog.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private ItemList SelectedItemListData { get; set; } = new ItemList();
        
        /// <summary>
        /// 
        /// SECTION: ITEM LIST
        /// 
        /// This param is for ItemList type dialog.
        /// 
        /// Kept this param as validation flags were not working properly.
        /// Need to adjust the flags based on bindings of the sub param 
        /// of SelectedItemListData.
        /// 
        /// </summary>
        private ButtonLayoutInfoModel? _selectedButtonLayoutName;
        public ButtonLayoutInfoModel? SelectedButtonLayoutName
        {
            get => _selectedButtonLayoutName;
            set
            {
                _selectedButtonLayoutName = value;
                IsErrorForButtonLayoutSelection = _selectedButtonLayoutName is null;
            }
        }
        
        /// <summary>
        /// 
        /// SECTION: ITEM LIST
        /// 
        /// This param is for ItemList type dialog.
        /// 
        /// Kept this param as validation flags were not working properly.
        /// Need to adjust the flags based on bindings of the sub param 
        /// of SelectedItemListData.
        /// 
        /// </summary>
        private string selectedCustomButtonSizeText = string.Empty;
        public string SelectedCustomButtonSizeText
        {
            get
            {
                return selectedCustomButtonSizeText;
            }
            set
            {
                IsErrorForButtonSizeSelection = false;
                selectedCustomButtonSizeText = value;
            }
        }

        /// <summary>
        /// 
        /// SECTION: ITEM LIST
        /// 
        /// This param is for ItemList type dialog.
        /// 
        /// Kept this param as validation flags were not working properly.
        /// Need to adjust the flags based on bindings of the sub param 
        /// of SelectedItemListData.
        /// 
        /// </summary>
        private string selectedCustomTextSizeText = string.Empty;
        public string SelectedCustomTextSizeText
        {
            get
            {
                return selectedCustomTextSizeText;
            }
            set
            {
                IsErrorForTextSizeSelection = false;
                selectedCustomTextSizeText = value;
            }
        }

        /// <summary>
        /// 
        /// SECTION: ITEM LIST
        /// 
        /// This param is for ItemList type dialog.
        /// 
        /// Kept this param as validation flags were not working properly.
        /// Need to adjust the flags based on bindings of the sub param 
        /// of SelectedItemListData.
        /// 
        /// </summary>
        private int selectedViewButtonAs = 0;
        public int SelectedViewButtonAs
        {
            get
            {
                return selectedViewButtonAs;
            }
            set
            {
                IsErrorForTextSizeSelection = false;
                IsErrorForButtonSizeSelection = false;
                selectedViewButtonAs = value;
            }
        }
        
        /// <summary>
        /// 
        /// SECTION: ITEM LIST
        /// 
        /// This param is for ItemList type dialog.
        /// 
        /// This param used as error flag upon not entering proper text in the
        /// item list fields.
        /// 
        /// This param is bound with the UI under ItemList Enum flag for Button
        /// Layout section.
        /// 
        /// </summary>
        private bool IsErrorForButtonLayoutSelection = false;
        private bool IsErrorForButtonSizeSelection = false;
        private bool IsErrorForTextSizeSelection = false;
        
        /// <summary>
        /// 
        /// SECTION: PAGE NAVIGATION
        /// 
        /// This param is for Page Navigation type dialog.
        /// 
        /// This param is bound with the selected value of the dropdown.
        /// 
        /// This param represents the selected value of dropdown and this is being
        /// updated through the initialized and save section to either preset the
        /// default data or edit data.
        /// 
        /// </summary>
        private NavigatorInfo? selectedTargetPage;
        public NavigatorInfo? SelectedTargetPage
        {
            get
            {
                return selectedTargetPage;
            }
            set
            {
                IsErrorForTargetPageSelection = false;
                selectedTargetPage = value;
            }
        }
        
        /// <summary>
        /// 
        /// SECTION: PAGE NAVIGATION
        /// 
        /// This param is for Page Navigation type dialog.
        /// 
        /// This param used as error flag upon not entering proper text in the
        /// Page Navigation drop down auto complete section.
        /// 
        /// This param is bound with the UI under PageNavigation Enum flag for 
        /// Page Navigation section.
        /// 
        /// </summary>
        private bool IsErrorForTargetPageSelection = false;
        
        /// <summary>
        /// 
        /// SECTION: TEXT
        /// 
        /// This param is for Text type dialog.
        /// 
        /// This param is bound with UI as Reference to the UI component.
        /// It can be used for obtaining the HTML formatted values entered
        /// by the User.
        /// 
        /// </summary>
        MudExRichTextEdit WidgetTextEditor { get; set; }
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is containing the default style for the image upload
        /// section. which would render the view as dotted border layout.
        /// 
        /// </summary>
        private const string DefaultDragClass = "relative rounded-lg border-2 border-dashed pa-4 mt-4 mud-width-full mud-height-full";
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param contains the default css classes, however this param 
        /// will be modified based on the events of drag. which would make 
        /// user see the drop area highlighted when dragged file and hover 
        /// over the area.
        /// 
        /// </summary>
        private string _dragClass = DefaultDragClass;
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param contains the progress of file conversion which got 
        /// selected. 
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection.
        /// 
        /// </summary>
        private int progress = 0;

        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param contains the selected file from the file picker window.
        /// 
        /// This param also is responsible for image conversion to base 64 and 
        /// obtaining other valueable info such as filename, MIME type, size etc.
        /// 
        /// Upon clearning the image with delete icon, this param will be set 
        /// to null again.
        /// 
        /// </summary>
        FileUpload? UploadedFile = null;

        public byte[] FileBytes { get; set; } = Array.Empty<byte>();

        public ImageInfoModel? UploadedImageInfoModel { get; set; }

        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is used to launch the system file picker window based on 
        /// the plateform.
        /// 
        /// </summary>
        private MudFileUpload<IBrowserFile>? _fileUpload;
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is for Media upload type dialog.
        /// 
        /// It contains the binding with validation for the selected non image file.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private bool isInvalidFileTypeUploaded = false;
        public bool IsInvalidFileUploaded
        {
            get 
            {
                return isInvalidFileTypeUploaded;
            }
            set
            {
                isInvalidFileTypeUploaded = value;
            } 
        }
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is for Media upload type dialog.
        /// 
        /// It contains the file size for the selected image.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private string imageFileSize = string.Empty;
        public string ImageFileSize
        {
            get 
            {
                return imageFileSize;
            }
            set
            {
                imageFileSize = value;
            } 
        }
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is for Media upload type dialog.
        /// 
        /// It contains the file MIME type for the selected image.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private string imageFileMIMEType = string.Empty;
        public string ImageFileMIMEType
        {
            get 
            {
                return imageFileMIMEType;
            }
            set
            {
                imageFileMIMEType = value;
            } 
        }
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is for Media upload type dialog.
        /// 
        /// It contains the file name for the selected image.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private string imageFileName = string.Empty;
        public string ImageFileName
        {
            get 
            {
                return imageFileName;
            }
            set
            {
                imageFileName = value;
            } 
        }
        
        /// <summary>
        /// 
        /// SECTION: MEDIA UPLOAD
        /// 
        /// This param is for Media upload type dialog.
        /// 
        /// It contains base 64 format of image.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private string imageBase64 = string.Empty;
        public string ImageBase64
        {
            get 
            {
                return imageBase64;
            }
            set
            {
                imageBase64 = value;
            } 
        }
        
        /// <summary>
        /// 
        /// SECTION: TEXT
        /// 
        /// This param is for Text type dialog.
        /// 
        /// This param is bound with the UI for data representation. This
        /// Param will be updated based on the User selection. however, 
        /// data will be bound and sent to parent screen upon saving.
        /// 
        /// </summary>
        private string widgetText = string.Empty;
        public string WidgetText
        {
            get 
            {
                return widgetText;
            }
            set 
            {
                widgetText = value;
            } 
        }

        public bool InAsyncCall { get; set; }

        private string SessionStorageKey => $"{DashboardLayoutIdWithDeviceType}-{ScreenLayoutDetailsModelInfo?.Identifier}";

        public List<ButtonLayoutInfoModel> AvailableButtonLayoutConfigs { get; set; } = new();
        
        /// <summary>
        /// 
        /// This method is being called from UI.
        /// 
        /// This method returns the style string to the UI. If user is 
        /// using the dialog as Text Add widget, the size of dialog will
        /// be increased otherwise the dialog size will remain samll.
        /// 
        /// </summary>
        /// 
        /// <returns>
        /// 
        /// This method returns Style string with differene in width.
        /// 
        /// </returns>
        private string GetRootLayoutStyle()
        {
            var effectiveStyle = (AddWidgetData.Id == (int)ScreenLayoutAddWidgetEnum.Text || AddWidgetData.Id == (int)ScreenLayoutAddWidgetEnum.MediaUpload) ? "width: 600px; border-radius: 8px; background-color: @AppColors.White;" : "width: 375px; border-radius: 8px; background-color: @AppColors.White;";
            effectiveStyle += " min-height: 200px; max-height: 85vh; overflow-y: auto !important;";
            return effectiveStyle;
        }
        
        /// <summary>
        /// 
        /// SECTION: TEXT
        /// 
        /// This param is for Text type dialog.
        /// 
        /// This method checks the text configured in the rich text editor.
        /// As editor provides the string in HTML format, this method checks
        /// characters configured in the field.
        /// 
        /// This method removes HTML tags and checks for only pure text added
        /// by user.
        /// 
        /// </summary>
        /// 
        /// <returns>
        /// 
        /// This method returns the bool value,
        /// 
        /// true : Yes, text limit has overflowed character limit of 250.
        /// false: No, text limit has not overflowed character limit of 250.
        /// 
        /// </returns>
        private bool IsTheTextSizeOverFlowLimit() 
        { 
            var plainText = Regex.Replace(widgetText, "<.*?>", string.Empty);
            return plainText.Length > 250;
        }
        
        /// <summary>
        /// 
        /// This method will be called upon click of the save button
        /// 
        /// This method is general for all types of the dialog. Based on the type
        /// of dialog, the binding to the object will vary.
        /// 
        /// </summary>
        public async Task OnClickOfSaveButton()
        {
            if (ScreenLayoutDetailsModelInfo == null)
            {
                return;
            }

            switch (AddWidgetData.Id)
            {
                case (int)ScreenLayoutAddWidgetEnum.Cart:
                    ScreenLayoutDetailsModelInfo.CartObj = SelectedCartData;

                    // Persist CartObj in the session storage if user configures from dashboard
                    if (FromDashboard)
                    {
                        await SessionStorageService?.SetItemAsync(SessionStorageKey, SelectedCartData);
                    }
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Header:
                    ScreenLayoutDetailsModelInfo.HeaderObj = SelectedHeaderValues;
                    break;
                case (int)ScreenLayoutAddWidgetEnum.ItemList:
                    if (SelectedButtonLayoutName == null ||SelectedButtonLayoutName.Equals(string.Empty))
                    {
                        IsErrorForButtonLayoutSelection = true;
                    }
                    if(SelectedViewButtonAs == (int)ButtonLayoutViewEnum.CustomSize)
                    {
                        IsErrorForButtonSizeSelection = SelectedCustomButtonSizeText.Equals(string.Empty);
                        IsErrorForTextSizeSelection = SelectedCustomTextSizeText.Equals(string.Empty);
                    }
                    if(IsErrorForTextSizeSelection || IsErrorForButtonSizeSelection || IsErrorForButtonLayoutSelection) return;
                    if (SelectedViewButtonAs != (int)ButtonLayoutViewEnum.CustomSize)
                    {
                        SelectedItemListData.CustomButtonSize = string.Empty;
                        SelectedItemListData.CustomTextSize = string.Empty;
                    }
                    else
                    {
                        SelectedItemListData.CustomButtonSize = SelectedCustomButtonSizeText;
                        SelectedItemListData.CustomTextSize = SelectedCustomTextSizeText;
                    }
                    SelectedItemListData.ViewButtonLayoutAs = SelectedViewButtonAs;
                    SelectedItemListData.ButtonLayoutName = SelectedButtonLayoutName?.Name ?? string.Empty;
                    SelectedItemListData.ButtonLayoutId = SelectedButtonLayoutName?.ButtonLayoutId ?? string.Empty;
                    ScreenLayoutDetailsModelInfo.ItemListObj = SelectedItemListData;

                    // Persist ItemListObj in the session storage if user configures from dashboard
                    if (FromDashboard)
                    {
                        await SessionStorageService?.SetItemAsync(SessionStorageKey, SelectedItemListData);
                    }
                    break;
                case (int)ScreenLayoutAddWidgetEnum.MediaUpload:
                    if (IsImageNotYetSelectedForUpload())
                    {
                        IsInvalidFileUploaded = true;
                        return;
                    }
                    var imageId = await UploadImageToServer();
                    if (!string.IsNullOrEmpty(imageId))
                    {
                        ScreenLayoutDetailsModelInfo.UploadedMediaId = imageId;
                    }
                    break;
                case (int)ScreenLayoutAddWidgetEnum.PageNavigation:
                    if(SelectedTargetPage == null || SelectedTargetPage.Equals(string.Empty))
                    {
                        IsErrorForTargetPageSelection = true;
                        return;
                    }
                    if (ScreenLayoutDetailsModelInfo.PageNavigationObj == null)
                    {
                        ScreenLayoutDetailsModelInfo.PageNavigationObj = new PageNavigation();
                    }
                    var selectedData = GetNavigationNameAndPath();
                    if(selectedData != null)
                    {
                        ScreenLayoutDetailsModelInfo.PageNavigationObj.PageName = SelectedTargetPage?.PageName ?? string.Empty;
                        ScreenLayoutDetailsModelInfo.PageNavigationObj.NavigationPath = selectedData.NavigationPath;
                    }

                    ScreenLayoutDetailsModelInfo.LayoutSwitchModel = SelectedLayoutSwitchModel.CloneDeep();

                    // Persist ItemListObj in the session storage if user configures from dashboard
                    if (FromDashboard)
                    {
                        await SessionStorageService?.SetItemAsync(SessionStorageKey, ScreenLayoutDetailsModelInfo.LayoutSwitchModel);
                    }
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Text:
                    var htmlText = await WidgetTextEditor.GetHtml();
                    var plainTextBytes = Encoding.UTF8.GetBytes(htmlText);
                    var base64Value = Convert.ToBase64String(plainTextBytes);
                    ScreenLayoutDetailsModelInfo.TextObj = base64Value;

                    // Persist TextObj in the session storage if user configures from dashboard
                    if (FromDashboard)
                    {
                        await SessionStorageService?.SetItemAsync(SessionStorageKey, base64Value);
                    }
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Switch:
                    ScreenLayoutDetailsModelInfo.LayoutSwitchModel = SelectedLayoutSwitchModel.CloneDeep();
                    // Persist TextObj in the session storage if user configures from dashboard
                    if (FromDashboard)
                    {
                        await SessionStorageService?.SetItemAsync(SessionStorageKey, ScreenLayoutDetailsModelInfo.LayoutSwitchModel);
                    }
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Scanner:
                    //TODO convert all the values to the ScreenLayoutDetailsModelInfo.LayoutSwitchModel
                    ScreenLayoutDetailsModelInfo.LayoutSwitchModel = SelectedLayoutSwitchModel.CloneDeep();
                    // Persist TextObj in the session storage if user configures from dashboard
                    if (FromDashboard)
                    {
                        await SessionStorageService?.SetItemAsync(SessionStorageKey, ScreenLayoutDetailsModelInfo.LayoutSwitchModel);
                    }
                    break;
                default:
                    break;
            }
            MudDialog?.Close<ScreenLayoutDetailsModel>(ScreenLayoutDetailsModelInfo);
        }

        private NavigatorInfo? GetNavigationNameAndPath()
        {
            return AddWidgetData.PageNavigationData.TargetPages.FirstOrDefault((item) => item.PageName == SelectedTargetPage?.PageName);
        }

        /// <summary>
        /// Uploads the image to the server.
        /// </summary>
        /// <returns>The id of the an uploaded image.</returns>
        private async Task<string?> UploadImageToServer()
        {
            if (UploadedFile == null || ScreenLayoutDetailsModelInfo == null)
            {
                return string.Empty;
            }

            // Display loader on the dialog
            InAsyncCall = true;

            var imageId = UploadedFile.Id;
            var fileName = UploadedFile.FileName;
            var fileNameWithoutExtension = fileName.Split(".").First();

            // If user configuring the image from dashboard then download the compressed image,
            // delete the uploaded image to server and persist the compressed image in SessionStorage
            if (FromDashboard)
            {
                // Fetch compressed image bytes from the server
                var imageDownloadResponse = await TerminalData.DataApi.ImageDownload(new() { ImageId = imageId });

                var imageBytes = imageDownloadResponse.Data;
                if (imageBytes is not null && imageBytes.Length != 0)
                {
                    // Persist the compressed image in session storage
                    var base64Image = $"data:{ImageFileMIMEType};base64,{Convert.ToBase64String(imageBytes)}";
                    ImageFileSize = GetImageFileSize(Convert.ToDouble(imageBytes.Length), ImageFileMIMEType);
                    _ = InvokeAsync(StateHasChanged);
                    LocalMediaInfoModel mediaUploadInfoModel = new()
                    {
                        Base64 = base64Image,
                        FileSize = ImageFileSize,
                        FileName = ImageFileName,
                        MimeType = ImageFileMIMEType,
                    };
                    await SessionStorageService?.SetItemAsync(SessionStorageKey, mediaUploadInfoModel);
                }
            }
          
            // Display loader on the dialog
            InAsyncCall = false;

            return imageId;
        }

        private bool IsImageNotYetSelectedForUpload()
        {
            return UploadedFile == null && ImageBase64.Equals(string.Empty);
        }
        
        /// <summary>
        /// 
        /// This Method will be called on click of the cancel button.
        /// 
        /// This method is also general for all types of dialog, resulting action is, 
        /// this dialog will be dismissed without saving the content.
        /// 
        /// </summary>
        public void OnClickOfCancelButton()
        {
            MudDialog?.Close();
        }
        
        /// <summary>
        /// 
        /// This method is bound with the UI and provides the title string
        /// to the dialog for respective types of widget.
        /// 
        /// </summary>
        /// <returns></returns>
        private string GetDialogTitle()
        {
            switch (AddWidgetData.Id)
            {
                case (int)ScreenLayoutAddWidgetEnum.Cart:return Strings.Cart;
                case (int)ScreenLayoutAddWidgetEnum.Drawers: return Strings.Drawers;
                case (int)ScreenLayoutAddWidgetEnum.Header: return Strings.Header;
                case (int)ScreenLayoutAddWidgetEnum.ItemList: return Strings.ItemList;
                case (int)ScreenLayoutAddWidgetEnum.LastTransactions: return Strings.LastTransactions;
                case (int)ScreenLayoutAddWidgetEnum.MediaUpload: return Strings.MediaUpload;
                case (int)ScreenLayoutAddWidgetEnum.PageNavigation:return Strings.PageNavigation;
                case (int)ScreenLayoutAddWidgetEnum.Reports: return Strings.Reports;
                case (int)ScreenLayoutAddWidgetEnum.Switch: return Strings.ScreenLayoutSwitchButton;
                case (int)ScreenLayoutAddWidgetEnum.Text:return Strings.Text;
                case (int)ScreenLayoutAddWidgetEnum.Scanner:return Strings.Scanner;
                default: return string.Empty;
            }
        }
        
        /// <summary>
        /// 
        /// This param is bound with the text of the Item List type of the dialog.
        /// 
        /// the labels of the Custom Button size and Custom text size will have 
        /// the opacity changed if view button layout as is selected as different
        /// from Custom size.
        /// 
        /// </summary>
        /// <returns></returns>
        private string GetOpacityBasedOnCondition()
        {
            return SelectedViewButtonAs == (int)ButtonLayoutViewEnum.CustomSize ? string.Empty : "opacity: 0.3";
        }
        
        /// <summary>
        /// 
        /// This method provides the suggestions for the auto complete textfield.
        /// 
        /// This method is used in the UI under Itme List section. If the text is 
        /// either empty or contains text which is already existing in the list then,
        /// the entire list will be shown.
        /// 
        /// Otherwise, it will match the parts entered by the user and return the 
        /// suggestions list.
        /// 
        /// </summary>
        private async Task<IEnumerable<ButtonLayoutInfoModel>> SearchButtonLayout(string value, CancellationToken token)
        {
            var isTextMatchesList = AvailableButtonLayoutConfigs.FirstOrDefault((item) => item.Name == value) != null;
            if (string.IsNullOrEmpty(value) || isTextMatchesList)
            {
                return AvailableButtonLayoutConfigs;
            }

            return AvailableButtonLayoutConfigs.Where(x => x.Name.Contains(value, StringComparison.InvariantCultureIgnoreCase));
        }

        /// <summary>
        /// 
        /// This method provides the suggestions for the auto complete textfield.
        /// 
        /// This method is used in the UI under Page Navigation section. If the text is 
        /// either empty or contains text which is already existing in the list then,
        /// the entire list will be shown.
        /// 
        /// Otherwise, it will match the parts entered by the user and return the 
        /// suggestions list.
        /// 
        /// </summary>
        private async Task<IEnumerable<NavigatorInfo>> SearchTargetPage(string value, CancellationToken token)
        {
            var isTextMatchesList = AddWidgetData.PageNavigationData.TargetPages.FirstOrDefault((item) => item.PageName == value) != null;
            if (string.IsNullOrEmpty(value) || isTextMatchesList)
            {
                return AddWidgetData.PageNavigationData.TargetPages;
            }
            else
            {
                return AddWidgetData.PageNavigationData.TargetPages.Where(x => x.PageName.Contains(value, StringComparison.InvariantCultureIgnoreCase));
            }
        }

        /// <summary>
        /// 
        /// Initialization method, called while creation of the dialog.
        /// 
        /// This method will work to set the default or edit flow data.
        /// 
        /// </summary>
        protected override async Task OnInitializedAsync()
        {
            if (ScreenLayoutDetailsModelInfo == null) 
            {
                ScreenLayoutDetailsModelInfo = new ScreenLayoutDetailsModel();
            }

            //This will always initialize the button,text color and size layout dropdowns if it is provided.
            InitializeButtonColorLayout();

            switch (AddWidgetData.Id)
            {
                case (int)ScreenLayoutAddWidgetEnum.Cart: InitializationOfCartSection(); break;
                case (int)ScreenLayoutAddWidgetEnum.Drawers: break;
                case (int)ScreenLayoutAddWidgetEnum.Header: InitializationOfHeaderSection(); break;
                case (int)ScreenLayoutAddWidgetEnum.ItemList: await InitializationOfItemListSectionAsync(); break;
                case (int)ScreenLayoutAddWidgetEnum.LastTransactions: break;
                case (int)ScreenLayoutAddWidgetEnum.MediaUpload: await InitializationOfMediaUploadSection(); break;
                case (int)ScreenLayoutAddWidgetEnum.PageNavigation: InitializationOfPageNavigationSection(); break;
                case (int)ScreenLayoutAddWidgetEnum.Reports: break;
                case (int)ScreenLayoutAddWidgetEnum.Switch: break; //TODO add initialization for Switch section
                case (int)ScreenLayoutAddWidgetEnum.Text: InitializationOfTextSection(); break;
            }
            await base.OnInitializedAsync();
        }
        
        /// <summary>
        /// 
        /// This method initializes the Cart section.
        /// 
        /// Here Data will be added if data is passed from the parent.
        /// Also initialized in case not data is passed with the default
        /// values.
        /// 
        /// </summary>
        private void InitializationOfCartSection()
        {
            if (ScreenLayoutDetailsModelInfo?.CartObj != null)
            {
                var serializedCart = System.Text.Json.JsonSerializer.Serialize(ScreenLayoutDetailsModelInfo.CartObj);
                SelectedCartData = System.Text.Json.JsonSerializer.Deserialize<Cart>(serializedCart) ?? new Cart();
            }
            if (SelectedCartData.FontSize==null || SelectedCartData.FontSize.Equals(string.Empty))
            {
                SelectedCartData.FontSize = AddWidgetData.CartData.FontSizeList[1];
            }
        }
        
        /// <summary>
        /// 
        /// This method initializes the Header section.
        /// 
        /// Here Data will be added if data is passed from the parent.
        /// Also initialized in case not data is passed with the default
        /// values.
        /// 
        /// </summary>
        private void InitializationOfHeaderSection()
        {
            if (ScreenLayoutDetailsModelInfo?.HeaderObj != null)
            {
                var serializedHeader = System.Text.Json.JsonSerializer.Serialize(ScreenLayoutDetailsModelInfo.HeaderObj);
                SelectedHeaderValues = System.Text.Json.JsonSerializer.Deserialize<Header>(serializedHeader) ?? new Header();
            }
        }
        
        /// <summary>
        /// 
        /// This method initializes the Media Upload section.
        /// 
        /// Here Data will be added if data is passed from the parent.
        /// Also initialized in case not data is passed with the default
        /// values.
        /// 
        /// </summary>
        private async Task InitializationOfMediaUploadSection()
        {
            var uploadImageId = ScreenLayoutDetailsModelInfo?.UploadedMediaId;
            if (string.IsNullOrEmpty(uploadImageId))
                return;

            InAsyncCall = true;

            // Fetch image from session storage first
            var localMediaInfoModel = await SessionStorageService!.GetItemAsync<LocalMediaInfoModel>(SessionStorageKey);

            if (localMediaInfoModel != null)
            {
                ImageFileName = localMediaInfoModel.FileName;
                ImageFileSize = localMediaInfoModel.FileSize;
                ImageFileMIMEType = localMediaInfoModel.MimeType;
                ImageBase64 = localMediaInfoModel.Base64.Split(",").Last();

                progress = 100;
                InAsyncCall = false;
                return;
            }

            var responseWrapperImageGet = await TerminalData.DataApi.ImageGet(new() { ImageId = uploadImageId });

            if (responseWrapperImageGet.IsSuccess)
            {
                UploadedImageInfoModel = responseWrapperImageGet.Data;
                if (UploadedImageInfoModel != null)
                {
                    var responseWrapperDownloadedImage = await TerminalData.DataApi.ImageDownload(new() { ImageId = UploadedImageInfoModel.ImageId });
                    if (!responseWrapperDownloadedImage.IsSuccess)
                    {
                        return;
                    }

                    var FileBytes = responseWrapperDownloadedImage.Data ?? [];
                    if (FileBytes.Length == 0)
                    {
                        return;
                    }

                    ImageBase64 = Convert.ToBase64String(FileBytes);
                    ImageFileName = UploadedImageInfoModel.FileName;
                    ImageFileMIMEType = UploadedImageInfoModel.MimeType;
                    ImageFileSize = GetImageFileSize(UploadedImageInfoModel.Size, UploadedImageInfoModel.MimeType);

                    progress = 100;
                }
            }
            InAsyncCall = false;
            _ = InvokeAsync(StateHasChanged);
        }

        private void InitializeButtonColorLayout()
        {
            if(AddWidgetData!=null && AddWidgetData.LayoutSwitchConfig != null)
            {
               ColorModels = AddWidgetData.LayoutSwitchConfig.Colors;
               FontSizes = AddWidgetData.LayoutSwitchConfig.FontSizes;
                if(SelectedLayoutSwitchModel != null) { 
                    if (!ColorModels.IsNullOrEmpty()) { 
                        SelectedLayoutSwitchModel.BackgroundSelectedColor = ColorModels?.FirstOrDefault((item) =>item.Value == AppColors.SecondaryGreen)??ColorModels?.First();
                        SelectedLayoutSwitchModel.FontSelectedColor = ColorModels?.FirstOrDefault((item) =>item.Value == AppColors.White)??ColorModels?.First();
                    }

                    if(!FontSizes.IsNullOrEmpty())
                    {
                        SelectedLayoutSwitchModel.FontSize = AddWidgetData.LayoutSwitchConfig?.FontSizes?[0]??string.Empty;
                    }
                }

                if (ScreenLayoutDetailsModelInfo != null && ScreenLayoutDetailsModelInfo.LayoutSwitchModel != null)
                {
                    SelectedLayoutSwitchModel = ScreenLayoutDetailsModelInfo?.LayoutSwitchModel.CloneDeep();
                }
            }

            
        }

        /// <summary>
        /// 
        /// This method initializes the Page Navigation section.
        /// 
        /// Here Data will be added if data is passed from the parent.
        /// Also initialized in case not data is passed with the default
        /// values.
        /// 
        /// </summary>
        private void InitializationOfPageNavigationSection()
        {
            SelectedTargetPage = AddWidgetData.PageNavigationData.TargetPages.
                FirstOrDefault(item => item.PageName == ScreenLayoutDetailsModelInfo?.PageNavigationObj?.PageName);
            if (SelectedTargetPage == null)
            {
                SelectedTargetPage = AddWidgetData.PageNavigationData.TargetPages.First(item => item.IsDefault);
            }
        }
        
        /// <summary>
        /// 
        /// This method initializes the Item list section.
        /// 
        /// Here Data will be added if data is passed from the parent.
        /// Also initialized in case not data is passed with the default
        /// values.
        /// 
        /// </summary>
        private async Task InitializationOfItemListSectionAsync()
        {
            await FetchAvailableButtonLayoutConfigs();
            if (ScreenLayoutDetailsModelInfo?.ItemListObj != null)
            {
                var serializedItemList = JsonSerializer.Serialize(ScreenLayoutDetailsModelInfo.ItemListObj);
                SelectedItemListData = JsonSerializer.Deserialize<ItemList>(serializedItemList) ?? new ItemList();
                SelectedViewButtonAs = SelectedItemListData.ViewButtonLayoutAs;
                SelectedCustomTextSizeText = SelectedItemListData.CustomTextSize;
                SelectedCustomButtonSizeText = SelectedItemListData.CustomButtonSize;
                SelectedButtonLayoutName = AvailableButtonLayoutConfigs.FirstOrDefault(x => x.ButtonLayoutId.Equals(SelectedItemListData.ButtonLayoutId));
            }
        }

        private async Task FetchAvailableButtonLayoutConfigs()
        {
            InAsyncCall = true;
            await InvokeAsync(StateHasChanged);

            var responseWrapper = await TerminalData.DataApi.ButtonLayoutSearch(new() { Limit = int.MaxValue });
            var responseData = responseWrapper.Data ?? new();

            if (responseData.Any())
            {
                AvailableButtonLayoutConfigs.Clear();
                AvailableButtonLayoutConfigs.AddRange(responseData);
            }

            InAsyncCall = false;
            await InvokeAsync(StateHasChanged);
        }
        
        /// <summary>
        /// 
        /// This method initializes the Text section.
        /// 
        /// Here Data will be added if data is passed from the parent.
        /// Also initialized in case not data is passed with the default
        /// values.
        /// 
        /// </summary>
        private void InitializationOfTextSection()
        {
            if (ScreenLayoutDetailsModelInfo?.TextObj != null)
            {
                var base64EncodedBytes = Convert.FromBase64String(ScreenLayoutDetailsModelInfo.TextObj);
                var htmlText = Encoding.UTF8.GetString(base64EncodedBytes);

                WidgetText = htmlText;
            }
        }
        
        /// <summary>
        /// 
        /// This method is bound with the Info icon present in the Item List type 
        /// of dialog.
        /// 
        /// Upon click the dialog will show the informative view for the scrollbar.
        /// This is specific to the view button layout as section.
        /// 
        /// </summary>
        /// 
        /// <param name="title">
        /// this param contains the dialog title which will be shown when launched.
        /// </param>
        /// 
        /// <param name="text">
        /// This param contains the actual information to be shown to the user.
        /// </param>
        /// 
        /// <param name="posBtn">
        /// The positive button for the user i.e. Ok.
        /// </param>
        /// 
        /// <param name="negBtn"></param>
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
        /// 
        /// This method will be setting the task as complete upon successful
        /// selection of image and clearing the css class to default style.
        /// 
        /// </summary>
        private async Task ClearAsync()
        {
            await (_fileUpload?.ClearAsync() ?? Task.CompletedTask);
            ClearDragClass();
        }
        
        /// <summary>
        /// 
        /// This method will present out the window to user for selection of
        /// file based on the configured type of file selection such as png,
        /// jpg, pdf etc.
        /// 
        /// </summary>
        /// <returns></returns>
        private Task OpenFilePickerAsync()
            => _fileUpload?.OpenFilePickerAsync() ?? Task.CompletedTask;

        /// <summary>
        /// Opens the sharable image library dialog and adds newly selected images to the current group,
        /// ensuring no duplicates are added based on ImageId.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <remarks>
        /// - Opens a MudBlazor dialog with max selectable images calculated dynamically.
        /// - Filters out already-added images from the selection.
        /// - Fetches file details only for new images and updates <c>ItemGroupImagesWebApp</c>.
        /// </remarks>
        private async Task OpenImageLibrary()
        {
            var dialogParams = new DialogParameters
        {
            { "MaxSelectableImages", MaxSelectableImages }
        };

            var options = new DialogOptions { CloseButton = false, MaxWidth = MaxWidth.Large, FullWidth = true, NoHeader = true };

            var dialog = DialogService.Show<SharableImageLibrary.SharableImageLibrary>("", dialogParams, options);
            var result = await dialog.Result;

            if (!result.Canceled && result.Data is List<ImageItemModel> selectedImages)
            {
                var selectedImage = selectedImages
                 .Select(img => img.ImageId)
                 .ToList();
                var getImageDetails = await GetFileFromIds(selectedImage);
                var file = getImageDetails.FirstOrDefault();

                ClearDragClass();


                UploadedFile = file;
                ImageFileName = file.FileName;
                ImageFileMIMEType = file.FileMIMEType;
                ImageFileSize = Utilities.GetReadableFileSize(
                selectedImages?.FirstOrDefault()?.Size.ToString() ?? string.Empty
                 );

                if (!IsInvalidFileUploaded)
                {
                    ImageBase64 = file.FileBase64;
                    FileBytes = Convert.FromBase64String(ImageBase64);
                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    ClearUploadedImage();
                }
            }
        }

        /// <summary>
        /// Handles the image capture button click event.
        /// Launches camera capture, validates the file type,
        /// uploads the image to the server, fetches uploaded image details,
        /// and updates the item group image list.
        /// </summary>
        private async Task OnCaptureImageClicked()
        {
            // Capture a photo using the camera service
            var capturedImage = await CameraService.CapturePhotoAsync();

            if (capturedImage == null)
                return;

            // Allowed MIME types for image upload
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };

            // Validate MIME type (case-insensitive)
            if (!allowedTypes.Contains(capturedImage.FileMIMEType.ToLower()))
                return;

            InAsyncCall = true;
            _ = InvokeAsync(StateHasChanged);

            // Upload the captured image to the server
            var uploadedImages = await UploadImagesToServer([capturedImage]);
            var uploadedImageIds = uploadedImages?.FirstOrDefault()?.ImageId;
            if (uploadedImageIds != null)
            {
                // Fetch uploaded image details using their IDs
                var getImage = await GetFileFromIds([uploadedImageIds]);
                if (uploadedImages != null)
                {
                    var file = getImage.FirstOrDefault();

                    ClearDragClass();


                    UploadedFile = file;
                    ImageFileName = file.FileName;
                    ImageFileMIMEType = file.FileMIMEType;
                    ImageFileSize = Utilities.GetReadableFileSize(
                    uploadedImages?.FirstOrDefault()?.Size.ToString() ?? string.Empty
                     );

                    if (!IsInvalidFileUploaded)
                    {
                        ImageBase64 = file.FileBase64;
                        FileBytes = Convert.FromBase64String(ImageBase64);
                        await InvokeAsync(StateHasChanged);
                    }
                    else
                    {
                        ClearUploadedImage();
                    }
                    _ = InvokeAsync(StateHasChanged);
                }
            }

            InAsyncCall = false;
        }

        /// <summary>
        /// Uploads the images to the server.
        /// </summary>
        /// <param name="uploadableImages">The list of images to upload.</param>
        /// <returns>The list of image IDs.</returns>
        private async Task<List<ImageInfoModel>> UploadImagesToServer(List<FileUpload> uploadableImages)
        {
            List<string> imageIds = new List<string>();
            List<ImageInfoModel> uploadedImages = new();
            foreach (var uplodableImage in uploadableImages)
            {
                    using var stream = new MemoryStream(uplodableImage.fileBytes);
                    ResponseWrapper<ImageInfoModel> imageUploadResponse = await TerminalData.DataApi.ImageUploadCreate(
                        stream,
                        uplodableImage.FileMIMEType,
                        new ImageUploadCreateRequest()
                        {
                            TenantId = TerminalData.DataApi.StoreUser.TenantId,
                            Name = uplodableImage.FileName,
                            Keywords = $"{uplodableImage.FileName}",
                            FileName = uplodableImage.FileName,
                            Description = string.Empty,
                            Body = uplodableImage.fileBytes
                        },
                        true
                    );
                    if (imageUploadResponse != null && imageUploadResponse.IsSuccess && imageUploadResponse.Data != null)
                    {
                        uploadedImages.Add(imageUploadResponse.Data);
                    }
                    stream.Close();
            }

            return uploadedImages;
        }

        /// <summary>
        /// Retrieves files from a list of image IDs.
        /// </summary>
        /// 
        /// <param name="imageIds">
        /// The list of image IDs
        /// </param>
        /// 
        /// <returns>
        /// The list of file uploads
        /// </returns>
        private async Task<List<FileUpload>> GetFileFromIds(List<string> imageIds)
        {
            List<FileUpload> fileUploads = new List<FileUpload>();
            if (imageIds != null && imageIds.Count > 0)
            {
                foreach (var id in imageIds)
                {
                    await Task.Run(async () =>
                    {
                        FileUpload fileupload = new FileUpload();

                        ResponseWrapper<ImageInfoModel> responseInfoWrapper = await TerminalData.DataApi.ImageGet(new ImageIdRequest()
                        {
                            ImageId = id,
                        }, true);

                        if (responseInfoWrapper != null && responseInfoWrapper.IsSuccess && responseInfoWrapper.Data != null)
                        {
                            ImageInfoModel imageInfoModel = responseInfoWrapper.Data;
                            ResponseWrapper<byte[]> responseImgWrapper = await TerminalData.DataApi.ImageDownload(new ImageDownloadRequest()
                            {
                                ImageId = id,
                                Height = 48,
                                Width = 48,
                            }, true);

                            if (responseImgWrapper != null && responseImgWrapper.IsSuccess && responseImgWrapper.Data != null)
                            {
                                fileupload = new FileUpload()
                                {
                                    Id = id,
                                    FileName = imageInfoModel.Name,
                                    FileBase64 = Convert.ToBase64String(responseImgWrapper.Data),
                                    fileBytes = responseImgWrapper.Data,
                                    FileMIMEType = imageInfoModel.MimeType,
                                    FileSize = Utilities.GetReadableFileSize(imageInfoModel.Size.ToString()),
                                };
                                fileUploads.Add(fileupload);
                            }
                        }
                    });
                }
            }
            return fileUploads;
        }


        /// <summary>
        /// 
        /// This method will set the additional css class to the string and will
        /// update the param used in UI. to indicate the highlighter upon dragging
        /// of file in area.
        /// 
        /// </summary>
        private void SetDragClass()
            => _dragClass = $"{DefaultDragClass} mud-border-secondary";
        
        /// <summary>
        /// 
        /// This function will reset the css class to its default value and update the
        /// param bound in the UI, it will show initial style of drop area.
        /// 
        /// </summary>
        private void ClearDragClass() => _dragClass = DefaultDragClass;
        
        /// <summary>
        /// 
        /// This method is responsible for conversion of selected file.
        /// 
        /// This method is being called from the starting point of file selection post 
        /// successful validation.
        /// 
        /// Here, Image is being converted to base 64. This method takes the time to 
        /// fully forge the base 64 of any selected image. Hence, Progress variable is
        /// handled through here.
        /// 
        /// This method will also update the progress of file conversion to base 64.
        /// 
        /// </summary>
        /// 
        /// <param name="file">
        /// 
        /// Here, file is the IBrowserFile chosen by the user from system through file
        /// picker
        /// 
        /// </param>
        /// 
        /// <param name="progress">
        /// 
        /// Here, progress and observable progress to constantly update the live progress
        /// of the file conversion.
        /// 
        /// </param>
        /// 
        /// <returns>
        /// 
        /// This method returns the base 64 of any image as string.
        /// 
        /// </returns>
        private async Task<string> ConvertFileToBase64WithProgressAsync(IBrowserFile file, IProgress<int> progress)
        {
            const int bufferSize = 81920; // 80 KB chunk size
            byte[] buffer = new byte[bufferSize];
            long totalBytesRead = 0;
            long totalBytes = file.Size;
            string base64String = string.Empty;

            try
            {
                using Stream fileStream = file.OpenReadStream(maxAllowedSize: AppConstants.MaxFileSizeForUploadOperation);
                using MemoryStream memoryStream = new MemoryStream();
                int bytesRead;
                while ((bytesRead = await fileStream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                {
                    await memoryStream.WriteAsync(buffer, 0, bytesRead);
                    totalBytesRead += bytesRead;
                    int progressPercentage = (int)((double)totalBytesRead / totalBytes * 100);
                    progress.Report(progressPercentage);
                }
                byte[] fileBytes = memoryStream.ToArray();
                base64String = Convert.ToBase64String(fileBytes);
            } catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return string.Empty;
            }

            return base64String;
        }

        /// <summary>
        /// 
        /// This method observes the updates in the progress and obtain the 
        /// bsae 64 obtained from conversion method
        /// 
        /// </summary>
        /// 
        /// <param name="file">
        /// Here, file is the IBrowserFile chosen by the user from system through file
        /// picker
        /// </param>
        /// 
        /// <returns>
        /// This method returns the base 64 of any image as string.
        /// </returns>
        private async Task<string> GetBase64FromIBrowserFile(IBrowserFile file)
        {
            var progressData = new Progress<int>(percent => 
            {
                Console.WriteLine($"Progress: {percent}%");
                progress = percent;
                InvokeAsync(StateHasChanged);
            });
            string base64String = await ConvertFileToBase64WithProgressAsync(file, progressData);
            Console.WriteLine("Base 64 : " + base64String);
            return base64String;
        }
        
        /// <summary>
        /// 
        /// This method is responsible for obtaining the size of 
        /// selected file.
        /// 
        /// Size will be calculated through the bytes and figured 
        /// through the division of 1024.
        /// 
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        private string GetImageFileSize(double fileSize, string mimeType) 
        {
            string[] sizeUnits = { "bytes", "KB", "MB", "GB", "TB" }; 
            int unitIndex = 0;
            var effectiveFileSize = fileSize;
            while (effectiveFileSize >= 1024 && unitIndex < sizeUnits.Length - 1) 
            {
                effectiveFileSize /= 1024; 
                unitIndex++; 
            }
            IsInvalidFileUploaded = !IsUploadedFileValid(unitIndex, fileSize, mimeType);
            return $"{effectiveFileSize:F2} {sizeUnits[unitIndex]}";
        }
        
        /// <summary>
        /// 
        /// Below method returns the bool value which indicates whether this
        /// file is within the certain size and of particular type.
        /// 
        /// Currently supported is only png, jpg, jpeg and size limit is 1.5mb
        /// 
        /// Add the supported type in future in the array to fill in the type
        /// of validation for file.
        /// 
        /// </summary>
        /// 
        /// <param name="unitIndex">
        /// This value indicates whether value is in bytes, kb, or mb
        /// </param>
        /// 
        /// <param name="file">
        /// This param contains the selected file.
        /// </param>
        /// 
        /// <returns>
        /// this will return
        /// true : if uploaded file is valid
        /// false: if uploaded file is not valid.
        /// </returns>
        private bool IsUploadedFileValid(int unitIndex, double fileSize, string mimeType)
        {
            string[] supportedTypes = { "png", "jpeg", "jpg" };
            if (unitIndex <= 2)
            {
                if(fileSize <= AppConstants.MaxFileSizeForUploadOperation)
                {
                    foreach (var type in supportedTypes) 
                    {
                        if (mimeType.Contains(type))
                        {
                            return true; 
                        }
                    }
                }
            }
            return false;
        }

        private void ClearUploadedImage()
        {
            progress = 0;
            UploadedFile = null;
            ImageBase64 = string.Empty;
            InvokeAsync(StateHasChanged);
        }

        private string GetImageFromBase64()
        {
            if (ImageBase64.Equals(string.Empty))
            {
                return AppStrings.MediaUploadIconPath;
            } else
            {
                return $"data:image/png;base64,{ImageBase64}";
            }
        }
    }
}
