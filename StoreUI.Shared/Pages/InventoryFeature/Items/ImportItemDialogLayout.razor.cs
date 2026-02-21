using System.Drawing.Text;
using System.Globalization;
using System.Text.RegularExpressions;
using Common.Utility.Models.Configs;
using Common.Utility.Models.Inventory.Item;
using EmbeddedApiInterface.Code.File;
using EmbeddedApiInterface.Requests;
using EmbeddedApiInterface.Service;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.Extensions;
using NPOI.SS.UserModel;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Item;
using StoreInterface.Models.TaxClass;
using StoreInterface.Models.Tenant;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Utils;
using StoreUI.Shared.Utils;

namespace StoreUI.Pages.Pages.InventoryFeature.Items
{
    public partial class ImportItemDialogLayout : AuthPageBase
    {
        [Inject] IDialogService DialogService { get; set; }
        DelimitedFileImport importer { get; set; }

        private MemoryStream? EditedStream;
        private MemoryStream? DownloadStream;
        private string FileName = string.Empty;

        [Inject] IOptions<ApiSettings>? ApiSettings { get; set; }

        [Inject] XlsxFileCloner Cloner { get; set; }
        [Inject] IJSRuntime JS { get; set; }
        [Inject] IUrlService UrlService { get; set; }


        /// <summary>
        /// This param contains the errors found in the validation.
        /// 
        /// The data inside this list is used to show the errors to the user
        /// </summary>
        List<ErrorModel> ErrorModelList = [];

        /// <summary>
        /// This param contains the list of all the records fetched from the 
        /// excel sheet.
        /// 
        /// This will have records inserted inside the excel and might be faulty
        /// hence will be processed from this list.
        /// </summary>
        public List<ItemData> ExcelFetchedDataList = [];

        /// <summary>
        /// This param contains all the records which has already passed the
        /// validations of data phase.
        /// 
        /// This list param might contain the duplicated entires but the entries
        /// are valid.
        /// </summary>
        public List<ItemData> ItemDataList = [];

        /// <summary>
        /// This param will contain the final list of importable items.
        /// 
        /// This param will not have duplicate entires but it will still have
        /// items which was overwritten or single item of duplicates and rest
        /// duplicates got skipped.
        /// </summary>
        public List<ItemData> ImportableItemDataList = [];

        /*/// <summary>
        /// This param contains only fresh entries which are neither duplicated
        /// nor skipped or overwritten.
        /// 
        /// Entries in this list are unique throughout.
        /// </summary>
        public List<ItemData> NewlyCreateItemDataList = new List<ItemData>();*/

        /// <summary>
        /// This param contains the entries which are invalid i.e. failed in
        /// the validation of data.
        /// </summary>
        public List<ItemData> InvalidItemDataList = [];

        /// <summary>
        /// Entries which are invalid, they are transferred to this skipped items
        /// list. 
        /// 
        /// this param will also contains the invalid as well as the duplicated 
        /// entries which are skipped when set the flag of Skipped duplicates.
        /// </summary>
        public List<ItemData> SkippedItemDataList = [];

        /// <summary>
        /// This param will contain  the items which is overwritten.
        /// 
        /// if flag is set for Overwrite items, then duplicated entries will
        /// be removed and single item got overwrite will be added to this list.
        /// </summary>
        public List<ItemData> OverwrittenItemDataList = [];

        /// <summary>
        /// Entries which are already in remote, they are transferred to this skipped 
        /// items list. 
        /// 
        /// this param will contain the  duplicated entries which are skipped when set 
        /// the flag of Skipped duplicates.
        /// </summary>
        public List<ItemData> RemoteSkippedItemDataList = [];

        /// <summary>
        /// This param will contain  the items which is overwritten.
        /// 
        /// if flag is set for Overwrite items, then duplicated entries will
        /// be removed and single item got overwrite will be added to this list.
        /// </summary>
        public List<ItemData> RemoteOverwrittenItemDataList = [];

        public List<ItemData> RemoteOverwrittenInActiveItemDataList = [];

        /// <summary>
        /// This param will contain the items which are duplicates in the ItemDataList
        /// </summary>
        public List<ItemData> DuplicateItemDataList = [];

        /// <summary>
        /// This param contains the list of categories fetched from the API.
        /// 
        /// This categories are used to check whether user inserted category is
        /// correct and matches with the ones at the API or not.
        /// 
        /// if Category do not match, then it will be considered default one.
        /// </summary>
        private List<CategoryModel> CategoryList = [];

        /// <summary>
        /// This param contains the list of brands fetched from the API.
        /// 
        /// This brands are used to check whether user inserted brand is
        /// correct and matches with the ones at the API or not.
        /// </summary>
        private List<BrandModel> BrandList = [];

        /// <summary>
        /// This param contains the list of units fetched from the API.
        /// 
        /// This units are used to check whether user inserted unit is
        /// correct and matches with the ones at the API or not.
        /// </summary>
        private List<UnitModel> UnitList = [];

        /// <summary>
        /// This param contains the list of merchant fetched from the API.
        /// 
        /// These merchants are used to check whether user inserted merchant is
        /// correct and matches with the ones at the API or not.
        /// </summary>
        private List<TenantMerchantModel> MerchantList = [];

        private List<TaxClassModel> TaxClassList = [];

        /// <summary>
        /// This param handles the page of the dialog.
        /// 
        /// If true, the user will be on first page where he can select the file
        /// and choose config to either skip or overwrite the items.
        /// 
        /// If false, the user will be shown the result of importable items.
        /// </summary>
        private bool IsUserOnFirstPage = true;

        /// <summary>
        /// This param is used to show the progress on the screen.
        /// </summary>
        /*private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                InvokeAsync(StateHasChanged);
            }
        }*/

        /// <summary>
        /// This param is used to show the size of the uploaded file.
        /// 
        /// This param will be assigned upon selecting the file from the 
        /// picker.
        /// </summary>
        private string uploadedFileSize = string.Empty;
        public string UploadedFileSize
        {
            get => uploadedFileSize;
            set
            {
                uploadedFileSize = value;
                InvokeAsync(StateHasChanged);
            }
        }

        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        string wrongFileAttachMsg = string.Empty;

        /// <summary>
        /// This param is used to identify the row number of the excel sheet.
        /// 
        /// This param will indicate the each row in the loop while fetching 
        /// the data from the excel sheet.
        /// </summary>
        int lineNumberCount = 1;
        int itemsSkippedCount = 0;

        /// <summary>
        /// This param is bound with the UI radio button to identify the selection
        /// of Skip duplicates.
        /// 
        /// if true : duplicates will be skipped.
        /// if false: duplicates will be overwritten.
        /// </summary>
        private bool isSkipDuplicates = true;
        public bool IsSkipDuplicates
        {
            get => isSkipDuplicates;
            set
            {
                isSkipDuplicates = value;
            }
        }

        /// <summary>
        /// This param contains the basic item listing and used in UI to render the data in the field.
        /// 
        /// Data will come from the API, as of now they are static and dummy data is defined in the Utilities.
        /// </summary>
        private List<ItemInventory> ItemListing = [];

        /// <summary>
        /// This param indicates the limit till the files can be uploaded.
        /// 
        /// This param is also will be used in to indicate the count validation.
        /// </summary>
        [Parameter]
        public int FileUploadLimit { get; set; } = 1;

        /// <summary>
        /// This param indicates the extensions allowed to upload in the component.
        /// 
        /// This param is bound with the UI in the upload file section.
        /// </summary>
        string[] fileExtension = { ".csv", ".xls", ".xlsx", "text/*", "application/vnd.ms-excel.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" };

        /// <summary>
        /// This param is the callback which will be called upon removing any file/files
        /// 
        /// After removing files, through this call back list of remaining files will be provided.
        /// </summary>
        [Parameter]
        public EventCallback<List<IBrowserFile>> OnUploadedFileRemove { get; set; }

        /// <summary>
        /// This param will contain the text which will be represent on the component.
        /// 
        /// i.e. Chosse items Upto 5 items...
        /// </summary>
        [Parameter]
        public string UploadSectionInfoText { get; set; } = string.Empty;

        /// <summary>
        /// This param cotains the listing of the uploaded files,
        /// 
        /// this param is used to track the files in internal component, also required to 
        /// handle the progress for edit flow.
        /// </summary>
        private List<IBrowserFile> UploadedFileList = [];

        /// <summary>
        /// This param is bound in the UI for the validation message.
        /// 
        /// This param is being updated with various types of message.
        /// </summary>
        private string ExcelUploadFieldValidationMsg = string.Empty;

        /// <summary>
        /// 
        /// This param is used to launch the system file picker window based on 
        /// the plateform.
        /// 
        /// </summary>
        private MudFileUpload<IReadOnlyList<IBrowserFile>>? _fileUpload;

        /// <summary>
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
        /// This param contains the selected file from the file picker window.
        /// 
        /// This param also is responsible for image conversion to base 64 and 
        /// obtaining other valueable info such as filename, MIME type, size etc.
        /// 
        /// Upon clearning the image with delete icon, this param will be set 
        /// to null again.
        /// 
        /// </summary>
        IReadOnlyList<IBrowserFile>? UploadedFile = null;

        /// <summary>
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

        private string sampleExcelFileLink = string.Empty;

        public string SampleExcelFileLink
        {
            get
            {
                return sampleExcelFileLink;
            }
            set
            {
                sampleExcelFileLink = value;
            }
        }

        /// <summary>
        /// 
        /// This param is containing the default style for the image upload
        /// section. which would render the view as dotted border layout.
        /// 
        /// </summary>
        private const string DefaultDragClass = "relative rounded-lg border-4 border-dashed pa-4 mud-width-full mud-height-full";

        /// <summary>
        /// This param contains the list of Page tips list.
        /// 
        /// This param is bound with the UI to show the list of page
        /// tip added here.
        /// 
        /// These Tips are static and being initialized in OnInitialized.
        /// </summary>
        private List<string> PageTipList = [];

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            PageTipList =
            [
                Strings.PageTip1,
                Strings.PageTip2,
                Strings.PageTip3,
                Strings.PageTip4,
                Strings.PageTip5,
                Strings.PageTip6,
                Strings.PageTip7,
                Strings.PageTip8,
                Strings.PageTip9,
                Strings.PageTip10,
                Strings.PageTip11,
                Strings.PageTip12,
                Strings.PageTip13,
                Strings.PageTip14,
            ];
            InitializePermissionFlags();
            await LoadInitialData();
        }

        public bool HasItemCreatePermission { get; private set; }
        public bool HasItemCreateOrEditPermission { get; private set; }
        public bool HasItemEditPermission { get; private set; }
        public bool HasItemDeletePermission { get; private set; }
        public bool HasItemEditOrDeletePermission { get; private set; }
        public bool HasItemEditOrDeleteOrViewPermission { get; private set; }
        public bool HasItemViewPermission { get; private set; }


        /// <summary>
        /// Caches all permission evaluations once to avoid repeated dataset iteration.
        /// Re-evaluated only on full page refresh (component re-creation).
        /// </summary>
        private void InitializePermissionFlags()
        {
            var utils = PermissionUtils.Instance;
            HasItemCreatePermission = utils.HasPermission(Permission.ItemCreate);
            HasItemEditPermission = utils.HasPermission(Permission.ItemEdit);
            HasItemDeletePermission = utils.HasPermission(Permission.ItemDelete);
            HasItemViewPermission = utils.HasPermission(Permission.ItemView);

            HasItemCreateOrEditPermission = HasItemCreatePermission || HasItemEditPermission;
            HasItemEditOrDeletePermission = HasItemEditPermission || HasItemDeletePermission;
            HasItemEditOrDeleteOrViewPermission =
                HasItemEditPermission || HasItemDeletePermission || HasItemViewPermission;
        }

        /// <summary>
        /// This method loads the category, brand and unit data from the api.
        /// 
        /// This method is also handles the loader on the screen.
        /// </summary>
        /// <returns></returns>
        private async Task LoadInitialData()
        {
            await IsBusyFor(async () => await Task.WhenAll(GetCategoryList(), GetBrandsList(), GetUnitsList(), GetMerchantsList(), GetSalesTaxClassList(), InitializeImportItemSampleLink()));
        }

        private async void OnClickOfSampleFileLink()
        {
            try
            {
                var result = await UrlService.LaunchUrlAsync(SampleExcelFileLink);
            }
            catch (Exception e)
            {
                Console.WriteLine("Error while downloading sample file : "+e.StackTrace);
            }
        }

        private async Task OnClickOfDownloadReport()
        {
            if (EditedStream == null) return;

            if (DownloadStream == null)
            {
                DownloadStream = Cloner.EditXlsxWithColumnAndStyle(EditedStream, 0, 0, ErrorModelList, addColumnAt: 0, newColumnHeader: "Remarks") as MemoryStream;
            }

            if (DownloadStream == null)
            {
                return;
            }
            DownloadStream.Position = 0;
            await Cloner.DownloadXlsxAsync(JS, DownloadStream, $"{FileName} -  Analysis Report.xlsx");
        }

        /// <summary>
        /// This method fetches the list of category from the API.
        /// 
        /// This fetched list is assigned to the global variable
        /// CategoryList.
        /// </summary>
        /// <returns></returns>
        private async Task GetCategoryList()
        {
            var response = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            });

            CategoryList = response?.Data ?? new();
            if (CategoryList.Count > 0)
            {
                var defaultCategory = CategoryList.FirstOrDefault(Item => Item.Default == true)?.Name ?? string.Empty;
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method fetches the list of brands from the API.
        /// 
        /// This fetched list is assigned to the global variable
        /// BrandList.
        /// </summary>
        /// <returns></returns>
        private async Task GetBrandsList()
        {
            var response = await TerminalData.DataApi.BrandSearch(new BrandSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            });
            BrandList = response?.Data ?? new();
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method fetches the list of units from the API.
        /// 
        /// This fetched list is assigned to the global variable
        /// UnitList.
        /// </summary>
        /// <returns></returns>
        private async Task GetUnitsList()
        {
            var response = await TerminalData.DataApi.UnitSearch(new UnitSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
            });
            UnitList = response?.Data ?? new();
            if (UnitList.Count > 0)
            {
                var defaultUnit = UnitList.FirstOrDefault(Item => Item.Default == true);
                var selectedUnitName = $"{defaultUnit.Name} - {defaultUnit.Abbreviation}";
            }
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method fetches the list of merchants from the API.
        /// 
        /// This fetched list is assigned to the global variable
        /// UnitList.
        /// </summary>
        /// <returns></returns>
        private async Task GetMerchantsList()
        {
            var response = await TerminalData.DataApi.TenantMerchantSearch(new StoreInterface.Models.Tenant.TenantMerchantSearchRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                Offset = 0,
                IncludeInactive = false,
                TenantId = TerminalData.LocalTerminalConfig.TenantId,
            });
            MerchantList = response?.Data ?? new();
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Loads the sales tax classes from the backend API and populates the local <see cref="TaxClassList"/>.
        /// 
        /// Use:
        /// - This method queries the API via <c>TerminalData.DataApi.TaxClassSearch</c> with a large paged request
        ///   and maps the returned items into the local <see cref="TaxClassModel"/> list used throughout the component
        ///   (for example when mapping imported items to <c>ItemModel</c>).
        /// 
        /// Called from:
        /// - <see cref="LoadInitialData()" /> as part of <c>Task.WhenAll(...)</c>.
        /// - <see cref="LoadInitialData()" /> is invoked from <c>OnAuthenticatedInitializedAsync()</c> during component initialization.
        /// 
        /// Returns:
        /// - A <see cref="Task"/> that completes when the API call and local list population are finished.
        /// - On success: <see cref="TaxClassList"/> is updated and <c>StateHasChanged</c> is invoked to refresh the UI.
        /// - On failure: an error dialog is shown with the API error message (or a generic message if none is provided).
        /// </summary>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation. No result value is returned.
        /// </returns>
        private async Task GetSalesTaxClassList()
        {
            var request = new StandardPagedRequest()
            {
                Limit = int.MaxValue,
                Order = 1,
                IncludeInactive = false,
            };
            ResponseWrapper<List<TaxClassModel>> responseWrapper = await TerminalData.DataApi.TaxClassSearch(request);
            if (responseWrapper != null && responseWrapper.IsSuccess)
            {
                TaxClassList.Clear();
                if (responseWrapper.Data?.Any() == true)
                {
                    TaxClassList = responseWrapper.Data.Select(item => new TaxClassModel
                    {
                        TaxClassId = item.TaxClassId,
                        Name = item.Name,
                        Active = item.Active,
                        Default = item.Default,
                        Description = item.Description,
                    }).ToList();

                    await InvokeAsync(StateHasChanged);
                }
            }
            else
            {
                await ShowDialog(Strings.Error, responseWrapper?.Error?.Message ?? Strings.SomethingWentWrong, false, Strings.Ok, null);
            }
        }

        /// <summary>
        /// 
        /// <para><b>What is use of this method.</b></para>
        /// Initializes the dialog's sample Excel file URL. When running in a browser it reads the URL from configured API settings;
        /// when running outside the browser it queries the tenant information and constructs a full sample file link using tenant web UI URL.
        /// 
        /// <para><b>From where it is being called.</b></para>
        /// Called from <c>LoadInitialData()</c> which is executed as part of component initialization in <c>OnAuthenticatedInitializedAsync()</c>.
        /// 
        /// <para><b>What are the parameters that are accepted (skip it if there are no params passed to method.)</b></para>
        /// This method accepts no parameters.
        /// 
        /// <para><b>What is the return type of the method (skip it if there is void return type.)</b></para>
        /// Returns a <c>Task</c> that completes when the initialization is finished.
        /// </summary>
        private async Task InitializeImportItemSampleLink()
        {
            if (OperatingSystem.IsBrowser())
            {
                if (ApiSettings?.Value?.ImportExcelSampleFileUrl != null)
                {
                    SampleExcelFileLink = ApiSettings.Value.ImportExcelSampleFileUrl;
                }
            }
            else
            {
                TenantModel? tenant = null;
                // Below call will be removed in next PR as once this PR merges on Dev, need to test the URL through the Dev environment. 
                var responseWrapper = await TerminalData.DataApi.TenantGet(new() { TenantId = TerminalData.LocalTerminalConfig.TenantId });
                if (responseWrapper.IsSuccess && responseWrapper.Data != null)
                {
                    tenant = responseWrapper.Data;
                }
                SampleExcelFileLink = Utilities.ObtainFullSampleFileLinkForImport(tenant?.WebUiUrl ?? string.Empty);
            }
        }

        /// <summary>
        /// This method contains the general implementation of the dialog 
        /// which is used in multiple places.
        /// 
        /// This dialog shows the informative dialog to the user. As StoreGeneralDialog
        /// this method is userful for showing any warning, updates or any information to
        /// the user.
        /// </summary>
        /// 
        /// <param name="title">
        /// This param contains the title of the dialog to be visible when dialog is open.
        /// </param>
        /// 
        /// <param name="contentText">
        /// This param contains the dialog text to be shown in the dialog.
        /// </param>
        /// 
        /// <param name="showNegativeButton">
        /// This param asks whether there shall be the negative button or not.
        /// </param>
        /// 
        /// <param name="positiveBtnText">
        /// This param asks for the text to be shown on the positive button.
        /// </param>
        /// 
        /// <param name="negativeBtnText">
        /// This param asks for the text to be shown on the negative button.
        /// </param>
        /// 
        /// <returns>
        /// True : If user has given positive response.
        /// False : If user has given negative response.
        /// </returns>
        private async Task<bool> ShowDialog(string title, string contentText, bool showNegativeButton, string positiveBtnText, string? negativeBtnText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, contentText },
                { dialog => dialog.PositiveBtnTxt, positiveBtnText },
                { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, showNegativeButton},
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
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
        /// This function will reset the css class to its default value and update the
        /// param bound in the UI, it will show initial style of drop area.
        /// 
        /// </summary>
        private void ClearDragClass()
            => _dragClass = DefaultDragClass;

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
        /// This method will be called immediatly upon selecting the file from
        /// the picker or being dragged and drop in area.
        /// 
        /// This method will be obtaining the IBrowserFile and its related 
        /// information such as name, size, MIME type, base 64 etc.
        /// 
        /// Also, there will be validation at this point as this method is 
        /// starting point of process for any selected file in the area.
        /// 
        /// </summary>
        private async void OnInputFileChanged(InputFileChangeEventArgs e)
        {
            ClearDragClass();
            var files = e.GetMultipleFiles();
            var IsLimitReached = (UploadedFileList.Count + files.Count) > FileUploadLimit;
            if (!IsLimitReached)
            {
                bool isAllFilesAreValidForUpload = true;
                UploadedFile = files;
                foreach (var file in UploadedFile)
                {
                    UploadedFileSize = GetExcelFileSize(file);
                    if (file.ContentType.Contains("text"))
                    {
                        if (file.ContentType != "text/csv")
                        {
                            IsInvalidFileUploaded = true;
                            ExcelUploadFieldValidationMsg = Strings.ExcelSheetUploadValidation25MB;
                            return;
                        }
                        else
                        {
                            IsInvalidFileUploaded = false;
                        }
                    }
                    if (IsInvalidFileUploaded)
                    {
                        isAllFilesAreValidForUpload = false;
                    }
                    else
                    {
                        UploadedFileList.Add(file);
                    }

                    await ReadExcel(file);
                }
                if (!isAllFilesAreValidForUpload)
                {
                    IsInvalidFileUploaded = true;
                    ExcelUploadFieldValidationMsg = Strings.ExcelSheetUploadValidation25MB;
                }
            }
            else
            {
                IsInvalidFileUploaded = true;
                ExcelUploadFieldValidationMsg = string.Format(CultureInfo.InvariantCulture, Strings.ExcelUploadCountValidation, FileUploadLimit);
            }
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
        private string GetExcelFileSize(IBrowserFile file)
        {
            double fileSize = file.Size;
            string[] sizeUnits = { "bytes", "KB", "MB", "GB", "TB" };
            int unitIndex = 0;
            while (fileSize >= 1024 && unitIndex < sizeUnits.Length - 1)
            {
                fileSize /= 1024;
                unitIndex++;
            }
            IsInvalidFileUploaded = !IsUploadedFileValid(unitIndex, file);
            ExcelUploadFieldValidationMsg = IsInvalidFileUploaded ? Strings.ImageUploadValidation : string.Empty;
            return $"{fileSize:F2} {sizeUnits[unitIndex]}";
        }

        /// <summary>
        /// Here the uploaded image is being cleared.
        /// </summary>
        private void ClearUploadedFile(IBrowserFile file)
        {
            UploadedFileList.Remove(file);
            ExcelFetchedDataList.Clear();
            ItemDataList.Clear();
            ResetImportableItems();
            OnUploadedFileRemove.InvokeAsync(UploadedFileList);
        }

        /// <summary>
        /// This method is bound in the UI.
        /// 
        /// This method provides the flag which indicates whether to 
        /// make the button enabled or disabled.
        /// </summary>
        /// <returns>
        /// true: Make button enable.
        /// false: make button disbled.
        /// </returns>
        private bool IsMakeNextButtonEnable()
        {
            return UploadedFileList.Count > 0;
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
        private bool IsUploadedFileValid(int unitIndex, IBrowserFile file)
        {
            var mimeType = file.ContentType;
            if (unitIndex <= 2)
            {
                if (file.Size <= AppConstants.MaxFileSizeForUploadOperation)
                {
                    foreach (var type in fileExtension)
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

        /// <summary>
        /// This method used for upload Excel and csv file.
        /// Also called StoreInterface and deserialize data here.
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        private async Task ReadExcel(IBrowserFile file)
        {
            try
            {
                int distance;
                lineNumberCount = 1;
                ErrorModelList = new List<ErrorModel>();
                ErrorModelList.Add(new ErrorModel { ErrorMessage = "Error list is empty." });
                importer = new();

                if (file != null && Path.GetExtension(file.Name).ToLower() == fileExtension[0] ||
                    Path.GetExtension(file.Name).ToLower() == fileExtension[1] || Path.GetExtension(file.Name).ToLower() == fileExtension[2])
                {
                    if (file.Size <= AppConstants.MaxFileSizeForUploadOperation)
                    {
                        ErrorModelList.Clear();
                        wrongFileAttachMsg = string.Empty;
                        ItemDataList = new List<ItemData>();
                        MemoryStream mst = new MemoryStream();
                        var stream = file.OpenReadStream();
                        await stream.CopyToAsync(mst);

                        mst.Position = 0;
                        if (EditedStream == null) { EditedStream = new MemoryStream(); }

                        await mst.CopyToAsync(EditedStream);
                        EditedStream.Position = 0;

                        mst.Position = 0;
                        importer.LoadFile(mst, file.Name);
                        FileName = Path.GetFileNameWithoutExtension(file.Name);
                        // Deserialize the file into a list of ItemData objects
                        List<ItemData> itemDataModel = importer.Deserialize<ItemData>();
                        var itemDataModelList = itemDataModel.Where(item => !item.IsObjectHasEmptyFields()).ToList();
                        ExcelFetchedDataList = itemDataModelList.Clone();

                        // List of errors on import.
                        //Not in use.
                        List<string> errors = importer.GetLineErrors();
                        if (errors != null && errors.Count > 0)
                        {
                            string msg = "Show alert message here";
                        }
                        stream.Dispose();
                    }
                    else
                    {
                        wrongFileAttachMsg = "Maximum file size allow up to 20 mb only.";
                    }
                }
                else
                {
                    wrongFileAttachMsg = "Invalid uploaded file, please upload .csv,.xls and .xlsx.";
                }
                Console.WriteLine($"data : {ItemDataList.Count}");
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                Console.WriteLine("Exception::=>" + msg);

            }
        }

        /// <summary>
        /// This method is responsible for processing the raw data obtained
        /// from the excel sheet.
        /// 
        /// This method will fill out the ItemData list along with the proper
        /// validations and conditional checks.
        /// 
        /// ItemName and Price are mandatory fields. if any one from these are 
        /// not proper then, those entries will be skipped.
        /// 
        /// other entries which has any validations issues will have the empty 
        /// value filled.
        /// </summary>
        /// <returns></returns>
        private async Task FetchItemDataFromExcelSheetData()
        {
            lineNumberCount = 0;
            if (ExcelFetchedDataList != null && ExcelFetchedDataList.Count > 0)
            {
                foreach (var item in ExcelFetchedDataList)
                {
                    lineNumberCount++;
                    item.Id = Guid.NewGuid().ToString("N");
                    var isAddTheEntry = CheckValidationForItemName(item, lineNumberCount) && CheckValidationForPrice(item, lineNumberCount);
                    if (isAddTheEntry)
                    {
                        var attributesAndValues = await GetAttributesAndValuesForItem(item);
                        var itemData = new ItemData();
                        itemData.Id = item.Id;
                        itemData.ItemName = item.ItemName.Trim();
                        itemData.ItemDescription = !(CheckValidationForDescription(item, lineNumberCount)) ? string.Empty : item.ItemDescription;
                        itemData.ItemPrice = item.ItemPrice;
                        itemData.VariablePrice = CheckValidationForVariablePrice(item, lineNumberCount);
                        itemData.AdditionalInfo = !CheckValidationForAdditionalInfo(item, lineNumberCount) ? string.Empty : item.AdditionalInfo;
                        itemData.Category = item.Category;
                        itemData.Merchant = item.Merchant;
                        itemData.Unit = item.Unit;
                        itemData.Brand = item.Brand;
                        itemData.Taxable = CheckValidationForTaxableValue(item, lineNumberCount);
                        itemData.TaxClass = item.TaxClass;
                        Tuple<string, string> quantitydata = FetchQuantityDetails(item, lineNumberCount);
                        itemData.TotalQuantity = quantitydata.Item1;
                        itemData.ReorderPoint = quantitydata.Item2;
                        itemData.SKU = CheckValidationAndAssignValueForSku(item, lineNumberCount, attributesAndValues != null && attributesAndValues.Count > 0);
                        itemData.Barcode = CheckValidationForBarcode(item, lineNumberCount, attributesAndValues != null && attributesAndValues.Count > 0);
                        itemData.AllowItemNote = CheckValidationForAllowNote(item);

                        CheckForDuplicateAttributeName(item, lineNumberCount);

                        var attribute1 = GetAttributeAndItsValues(item.Attribute1, item.Attribute1Values, lineNumberCount, 1, item);
                        itemData.Attribute1 = attribute1.Item1;
                        itemData.Attribute1Values = attribute1.Item2;

                        var attribute2 = GetAttributeAndItsValues(item.Attribute2, item.Attribute2Values, lineNumberCount, 2, item);
                        itemData.Attribute2 = attribute2.Item1;
                        itemData.Attribute2Values = attribute2.Item2;

                        var attribute3 = GetAttributeAndItsValues(item.Attribute3, item.Attribute3Values, lineNumberCount, 3, item);
                        itemData.Attribute3 = attribute3.Item1;
                        itemData.Attribute3Values = attribute3.Item2;

                        var attribute4 = GetAttributeAndItsValues(item.Attribute4, item.Attribute4Values, lineNumberCount, 4, item);
                        itemData.Attribute4 = attribute4.Item1;
                        itemData.Attribute4Values = attribute4.Item2;

                        var attribute5 = GetAttributeAndItsValues(item.Attribute5, item.Attribute5Values, lineNumberCount, 5, item);
                        itemData.Attribute5 = attribute5.Item1;
                        itemData.Attribute5Values = attribute5.Item2;

                        var attribute6 = GetAttributeAndItsValues(item.Attribute6, item.Attribute6Values, lineNumberCount, 6, item);
                        itemData.Attribute6 = attribute6.Item1;
                        itemData.Attribute6Values = attribute6.Item2;

                        var attribute7 = GetAttributeAndItsValues(item.Attribute7, item.Attribute7Values, lineNumberCount, 7, item);
                        itemData.Attribute7 = attribute7.Item1;
                        itemData.Attribute7Values = attribute7.Item2;

                        var attribute8 = GetAttributeAndItsValues(item.Attribute8, item.Attribute8Values, lineNumberCount, 8, item);
                        itemData.Attribute8 = attribute8.Item1;
                        itemData.Attribute8Values = attribute8.Item2;

                        var attribute9 = GetAttributeAndItsValues(item.Attribute9, item.Attribute9Values, lineNumberCount, 9, item);
                        itemData.Attribute9 = attribute9.Item1;
                        itemData.Attribute9Values = attribute9.Item2;

                        var attribute10 = GetAttributeAndItsValues(item.Attribute10, item.Attribute10Values, lineNumberCount, 10, item);
                        itemData.Attribute10 = attribute10.Item1;
                        itemData.Attribute10Values = attribute10.Item2;

                        var isVariantNotExceeded = await CheckValidationForVariantsLimit(item, lineNumberCount);

                        if (!isVariantNotExceeded)
                        {
                            itemData.ClearAllAttributeAndValues();
                        }

                        ItemDataList.Add(itemData);

                    }
                    else
                    {
                        InvalidItemDataList.Add(item);
                    }
                }
                itemsSkippedCount = ErrorModelList.Count > 0 ? ErrorModelList.Count : 0;
            }
        }

        /// <summary>
        /// Validates the 'VariablePrice' field of the provided <see cref="ItemData"/> object.
        /// - This method checks if the 'VariablePrice' value starts with a valid character ('y', 't', 'n', or 'f').
        /// - If the value is invalid, it adds an error to the <see cref="ErrorModelList"/>.
        /// - Called from <see cref="FetchItemDataFromExcelSheetData"/> during the import process to validate each item's variable price.
        /// </summary>
        /// 
        /// <param name="itemData">
        /// The item data object containing the 'VariablePrice' field to validate.
        /// </param>
        /// 
        /// <param name="rowNumber">
        /// The row number in the Excel sheet for error reporting.
        /// </param>
        /// 
        /// <returns>
        /// The original 'VariablePrice' value from the item data.
        /// </returns>
        private string CheckValidationForVariablePrice(ItemData itemData, int rowNumber)
        {
            if (!string.IsNullOrWhiteSpace(itemData.VariablePrice))
            {
                var data = itemData.VariablePrice.Trim()[0];
                char firstChar = char.ToLower(data);
                if (!(firstChar == 'y' || firstChar == 't' || firstChar == 'n' || firstChar == 'f'))
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 14, ErrorMessage = string.Format(Strings.MustStartWithYTNF, Strings.VariablePrice), RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                }
            }
            return itemData.VariablePrice;
        }

        /// <summary>
        /// Validates the 'Taxable' field of an imported <see cref="ItemData"/> row.
        /// What is the use of this method:
        /// - Ensures that when the 'Taxable' field is provided it starts with one of the allowed
        ///   characters: 'y', 't', 'n', or 'f' (case-insensitive). If the value is invalid, an
        ///   <see cref="ErrorModel"/> is added to <see cref="ErrorModelList"/> describing the issue.
        /// From where it is being called:
        /// - This method is called from <see cref="FetchItemDataFromExcelSheetData"/> while processing
        ///   each imported row from the Excel/CSV file.
        /// <param name="itemData">The item row being validated.</param>
        /// <param name="rowNumber">The Excel row number used for error reporting.</param>
        /// <returns>
        /// Returns the original <c>Taxable</c> string value from <paramref name="itemData"/>.
        /// </returns>
        private string CheckValidationForTaxableValue(ItemData itemData, int rowNumber)
        {
            if (!string.IsNullOrWhiteSpace(itemData.Taxable))
            {
                var data = itemData.Taxable.Trim()[0];
                char firstChar = char.ToLower(data);
                if (!(firstChar == 'y' || firstChar == 't' || firstChar == 'n' || firstChar == 'f'))
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 14, ErrorMessage = string.Format(Strings.MustStartWithYTNF, Strings.Taxable), RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                }
            }
            return itemData.Taxable;
        }

        /// <summary>
        /// Gets the color index for the orange (light yellow) background.
        /// - Used to highlight rows with warnings in Excel reports.
        /// - Called from various validation methods to set the background color for warning errors.
        /// </summary>
        /// 
        /// <returns>
        /// The color index for light yellow (orange) as a <see cref="short"/>.
        /// </returns>
        private short GetOrangeIndex()
        {
            return (short)IndexedColors.LightYellow.Index;
        }

        /// <summary>
        /// Gets the color index for the red (coral) background.
        /// - Used to highlight rows with critical errors in Excel reports.
        /// - Called from various validation methods to set the background color for error rows.
        /// </summary>
        /// 
        /// <returns>
        /// The color index for coral (red) as a <see cref="short"/>.
        /// </returns>
        private short GetRedIndex()
        {
            return (short)IndexedColors.Coral.Index;
        }

        private Tuple<string, string> FetchQuantityDetails(ItemData itemData, int rowNumber)
        {
            int number;

            bool isQuantityCorrect = true;
            bool isReorderPointCorrect = true;

            bool isQuantityEmpty = string.IsNullOrWhiteSpace(itemData.TotalQuantity);
            bool isReorderPointEmpty = string.IsNullOrWhiteSpace(itemData.ReorderPoint);

            bool isQuantityHasValidValue = int.TryParse(itemData.TotalQuantity, out number);
            bool isReorderPointHasValidValue = int.TryParse(itemData.ReorderPoint, out number);

            bool isQuantityInNegativeNumber = isQuantityHasValidValue ? Convert.ToDecimal(itemData.TotalQuantity) < 0 : false;
            bool isQuantityExceedsLimit = isQuantityHasValidValue ? Convert.ToDecimal(itemData.TotalQuantity) > 99999 : false;
            bool isReorderPointInNegativeNumber = isReorderPointHasValidValue ? Convert.ToDecimal(itemData.ReorderPoint) < 0 : false;
            bool isReorderPointExceedsLimit = isReorderPointHasValidValue ? Convert.ToDecimal(itemData.ReorderPoint) > 99999 : false;

            if (!isQuantityEmpty)
            {
                if (isQuantityHasValidValue)
                {
                    if (isQuantityInNegativeNumber)
                    {
                        isQuantityCorrect = false;
                        ErrorModelList.Add(new ErrorModel
                        {
                            ErrorTypeId = 3,
                            ErrorMessage = "Total Quantity cannot be negative.",
                            BackgroundColorIndex = GetOrangeIndex(),
                            RowNumber = rowNumber
                        }
                        );
                    }

                    if (isQuantityExceedsLimit)
                    {
                        isQuantityCorrect = false;
                        ErrorModelList.Add(new ErrorModel
                        {
                            ErrorTypeId = 3,
                            ErrorMessage = "Total Quantity cannot exceed 99999.",
                            BackgroundColorIndex = GetOrangeIndex(),
                            RowNumber = rowNumber
                        });
                    }

                    if (!isReorderPointEmpty)
                    {
                        if (isReorderPointHasValidValue)
                        {
                            if (isReorderPointInNegativeNumber)
                            {
                                isReorderPointCorrect = false;
                                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 6, ErrorMessage = "Reorder Point cannot be negative.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                            }

                            if (isReorderPointExceedsLimit)
                            {
                                isReorderPointCorrect = false;
                                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 6, ErrorMessage = "Reorder Point cannot exceed 99999.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                            }
                        }
                        else
                        {
                            isReorderPointCorrect = false;
                            ErrorModelList.Add(new ErrorModel { ErrorTypeId = 6, ErrorMessage = "Reorder Point format is invalid.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                        }
                    }
                    var quantity = isQuantityCorrect ? itemData.TotalQuantity : string.Empty;
                    var reorderPoint = isReorderPointCorrect ? itemData.ReorderPoint : string.Empty;

                    return Tuple.Create(quantity, reorderPoint);
                }
                else
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 3, ErrorMessage = "Total Quantity format is invalid.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                    return Tuple.Create(string.Empty, string.Empty);
                }
            }
            else
            {
                if (!isReorderPointEmpty)
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 3, ErrorMessage = "Total Quantity is missing; Reorder Point has been ignored.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                }
                return Tuple.Create(string.Empty, string.Empty);
            }
        }
        private string GetValidTotalQuantity(ItemData itemData)
        {
            int number;
            return (!string.IsNullOrEmpty(itemData.TotalQuantity) && int.TryParse(itemData.TotalQuantity, out number) && Convert.ToDecimal(itemData.TotalQuantity) >= 0 && Convert.ToDouble(itemData.TotalQuantity) <= 99999) ? itemData.TotalQuantity : string.Empty;
        }

        /// <summary>
        /// This Method checks validations in the attribute and its values.
        /// 
        /// If there are any validation issues, then attribute and its repective
        /// value will be made empty.
        /// 
        /// If duplicate values are found in the attribute's value, duplicate value
        /// is being erased and remaining values will be used.
        /// 
        /// This method provides processed attribute name and its value.
        /// </summary>
        /// 
        /// <param name="attributeName">
        /// This param requires the attribute name inserted in the excel sheet
        /// </param>
        /// 
        /// <param name="attributeValue">
        /// This param requires the valiue of the attribute inserted in the excel 
        /// sheet.
        /// </param>
        /// 
        /// <param name="rowNumber">
        /// This param contains the details related to the row number on which current 
        /// processing is.
        /// </param>
        /// 
        /// <param name="attributeNumber">
        /// This param is used to identify which number of attribute is current being
        /// processed.
        /// 
        /// This is also helpful in identifying and erasing the entire attribute if 
        /// duplicated.
        /// </param>
        /// 
        /// <param name="item">
        /// This is the instance of entire item data which could provide the other
        /// values of the attributes and their respective values.
        /// </param>
        /// 
        /// <returns>
        /// This method provides the Tuple of data in which first item is the attribute
        /// name in the string format
        /// 
        /// the second item is the attribute value in the string format.
        /// </returns>
        private Tuple<string, string> GetAttributeAndItsValues(string attributeName, string attributeValue, int rowNumber, int attributeNumber, ItemData item)
        {
            var attribute = attributeName.Trim();
            var values = attributeValue.Trim();
            attribute = attribute.Trim(',');
            values = values.Trim(',');
            GetDuplicateAttValues(attributeValue, rowNumber);
            if (!IsValidateAttribute(attribute, values, rowNumber))
            {
                return Tuple.Create(string.Empty, string.Empty);
            }

            List<string> attributeNameList =
            [
                item.Attribute1,
                item.Attribute2,
                item.Attribute3,
                item.Attribute4,
                item.Attribute5,
                item.Attribute6,
                item.Attribute7,
                item.Attribute8,
                item.Attribute9,
                item.Attribute10,
            ];

            for (int i = 0; i < attributeNumber - 1; i++)
            {
                if (attributeNameList[i].Equals(attributeName, StringComparison.OrdinalIgnoreCase))
                {
                    return Tuple.Create(string.Empty, string.Empty);
                }
            }

            var removedDuplicatedValues = string.Join(", ", attributeValue.Split(',')
                                                     .Select(s => s.Trim())
                                                     .GroupBy(s => s.ToLower())
                                                     .Select(g => g.First()));
            return Tuple.Create(attributeName, removedDuplicatedValues.TrimEnd());
        }

        /// <summary>
        /// This method used for validte attribute and attribute value input.
        /// </summary>
        /// <param name="attribute"></param>
        /// <param name="attributevalue"></param>
        /// <param name="rowNumber"></param>
        /// <returns>bool</returns>
        private bool IsValidateAttribute(string attribute, string attributevalue, int rowNumber)
        {
            bool status = true;
            if (!string.IsNullOrEmpty(attribute.Trim()) && !string.IsNullOrEmpty(attributevalue.Trim()))
            {
                if (attribute.Length > 50)
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 9, ErrorMessage = "Attribute name cannot exceed 50 characters.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                    status = false;
                }

                attributevalue = attributevalue.Trim();
                if (attributevalue.Contains(","))
                {
                    string[] valuesArray = attributevalue.Split(",");
                    if (valuesArray != null && valuesArray.Length > 0)
                    {
                        for (int i = 0; i < valuesArray.Length; i++)
                        {
                            if (valuesArray[i].Length > 50)
                            {
                                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 10, ErrorMessage = "Attribute value cannot exceed 50 characters. ", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                                status = false;
                            }
                        }
                    }
                }
                else
                {
                    //Applied the fix incase user provide attribute values with out comma seperated.
                    if (attributevalue.Length > 50)
                    {
                        ErrorModelList.Add(new ErrorModel { ErrorTypeId = 10, ErrorMessage = "Attribute value cannot exceed 50 characters. ", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                        status = false;
                    }
                }
            }
            else
            {
                if (string.IsNullOrEmpty(attribute) && !string.IsNullOrEmpty(attributevalue))
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 9, ErrorMessage = "Attribute Name is missing; Attribute Value has been ignored.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                    status = false;
                }
                if (!string.IsNullOrEmpty(attribute) && string.IsNullOrEmpty(attributevalue))
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 10, ErrorMessage = "Attribute Value is missing; Attribute Name Value has been ignored. ", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                    status = false;
                }
            }

            return status;
        }

        /// <summary>
        /// This method used for check duplicate values.
        /// </summary>
        /// <param name="attributeValues"></param>
        /// <param name="rowNumber"></param>
        /// <returns></returns>
        private int GetDuplicateAttValues(string attributeValues, int rowNumber)
        {
            int duplicateCount = 0;
            attributeValues = attributeValues.Contains(" ") ? attributeValues.Trim() : attributeValues;
            if (attributeValues.Contains(","))
            {
                string[] attributeValue = attributeValues.Split(",");
                var duplicates = attributeValue
                    .Select(s => s.Trim())
                    .GroupBy(s => s.ToLower())
                    .Where(x => x.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();
                duplicateCount = duplicates.Count();
                if (duplicateCount > 0)
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 10, ErrorMessage = "Duplicate attribute values are not allowed.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                }

            }
            return duplicateCount;
        }

        /// <summary>
        /// This method identifies the uploaded file extension and 
        /// based on that it will return the icon path.
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        private string GetIconForUploadedFile(IBrowserFile file)
        {
            if (file.Name.Contains(".csv"))
            {
                return AppStrings.CSVIconPath;
            }
            else
            {
                return AppStrings.ExcelIconPath;
            }
        }

        private async Task<bool> CheckValidationForVariantsLimit(ItemData itemData, int rowNumber)
        {
            bool status = true;
            var attributesAndValues = await GetAttributesAndValuesForItem(itemData);
            var list = await GetItemVariants(itemData, attributesAndValues) ?? [];
            if (list.Count > 500)
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 11, ErrorMessage = "To proceed, reduce attributes or values as generated variants exceed 500. For now all attributes have been discarded.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                status = false;
            }
            return status;
        }

        /// <summary>
        /// This method checks whether Item name is empty or not.
        /// 
        /// If Item name is not empty then it checks the length of the item name.
        /// whether it is greater than 50 characters or not.
        /// </summary>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <returns>
        /// True : If item name is valid.
        /// False: If item name is not valid.
        /// </returns>
        private bool CheckValidationForItemName(ItemData itemData, int rowNumber)
        {
            bool status = true;
            if (string.IsNullOrEmpty(itemData.ItemName))
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 1, ErrorMessage = $"Item Name cannot be empty.", BackgroundColorIndex = GetRedIndex(), RowNumber = rowNumber });
                status = false;
            }
            else if (itemData.ItemName.Length > 50)
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 1, ErrorMessage = $"Item Name cannot exceed 50 characters.", RowNumber = rowNumber, BackgroundColorIndex = GetRedIndex() });
                status = false;
            }
            return status;
        }

        /// <summary>
        /// This method checks for the Price field whether it is empty or not.
        /// 
        /// If Field is not empty then it checks for the format as well as the limit
        /// of the price.
        /// </summary>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <returns>
        /// True : If price is valid.
        /// False: If price is not valid.
        /// </returns>
        private bool CheckValidationForPrice(ItemData itemData, int rowNumber)
        {
            bool status = true;
            double price;
            if (!string.IsNullOrEmpty(itemData.ItemPrice))
            {
                if (double.TryParse(itemData.ItemPrice, out price))
                {
                    if (Convert.ToDecimal(itemData.ItemPrice) < 0)
                    {
                        ErrorModelList.Add(new ErrorModel { ErrorTypeId = 2, ErrorMessage = "Item Price cannot be negative. ", BackgroundColorIndex = GetRedIndex(), RowNumber = rowNumber });
                        status = false;
                    }

                    if (Convert.ToDouble(itemData.ItemPrice) > 99999.99)
                    {
                        ErrorModelList.Add(new ErrorModel { ErrorTypeId = 2, ErrorMessage = "Item Price cannot exceed 99999.99.", BackgroundColorIndex = GetRedIndex(), RowNumber = rowNumber });
                        status = false;
                    }
                }
                else
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 2, ErrorMessage = "Item Price format is invalid.", BackgroundColorIndex = GetRedIndex(), RowNumber = rowNumber });
                    status = false;
                }
            }
            else
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 2, ErrorMessage = "Item Price cannot be empty.", BackgroundColorIndex = GetRedIndex(), RowNumber = rowNumber });
                status = false;
            }
            return status;
        }

        /// <summary>
        /// This method checks for the description field whether it is empty or not.
        /// 
        /// If Description is not empty then it checks the length of the description.
        /// Description within 250 characters is valid.
        /// </summary>
        /// 
        /// <param name="rowNumber">
        /// This param contains the rownumber for the excel sheet record.
        /// </param>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <returns>
        /// True : If Description is valid.
        /// False: If Description is not valid.
        /// </returns>
        private bool CheckValidationForDescription(ItemData itemData, int rowNumber)
        {
            bool status = true;
            if (!string.IsNullOrEmpty(itemData.ItemDescription) && itemData.ItemDescription.Length > 250)
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 4, ErrorMessage = "Item Description cannot exceed 250 characters.", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                status = false;
            }
            return status;
        }

        /// <summary>
        /// This method checks for the Additional info field whether it is empty or not.
        /// 
        /// If Additional info is not empty then it checks the length of the Additional info.
        /// Additional info within 250 characters is valid.
        /// </summary>
        /// 
        /// <param name="rowNumber">
        /// This param contains the rownumber for the excel sheet record.
        /// </param>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <returns>
        /// True : If Additional info is valid.
        /// False: If Additional info is not valid.
        /// </returns>
        private bool CheckValidationForAdditionalInfo(ItemData itemData, int rowNumber)
        {
            bool status = true;
            if (!string.IsNullOrEmpty(itemData.AdditionalInfo) && itemData.AdditionalInfo.Length > 250)
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 5, ErrorMessage = "Additional Info cannot exceed 250 characters. ", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                status = false;
            }
            return status;
        }

        /// <summary>
        /// This method checks for the SKU field validations.
        /// 
        /// If SKU is not empty then character limit is verified.
        /// which shall be within 20 characters.
        /// 
        /// Also if within the 20 characters, then it checks for 
        /// the SKU pattern i.e. it should be alphanumeric and hyphen.
        /// </summary>
        ///
        /// <param name="rowNumber">
        /// This param contains the rownumber for the excel sheet record.
        /// </param>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <returns>
        /// Sku Data to assign to any calling param.
        /// </returns>
        private string CheckValidationAndAssignValueForSku(ItemData itemData, int rowNumber, bool IsVariantPresent)
        {
            string sku = string.Empty;
            if (IsVariantPresent)
            {
                if (!string.IsNullOrEmpty(itemData.SKU))
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 7, ErrorMessage = "SKU should not be provided when attributes and values exist.", BackgroundColorIndex = GetOrangeIndex(), RowNumber = rowNumber });
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(itemData.SKU))
                {
                    if (itemData.SKU.Length > 20)
                    {
                        ErrorModelList.Add(new ErrorModel { ErrorTypeId = 7, ErrorMessage = "SKU must be 20 digits or fewer.", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                        sku = Utilities.GenerateSku();
                    }
                    else
                    {
                        sku = itemData.SKU;
                    }
                }
                else
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 7, ErrorMessage = "SKU is empty and will be auto-generated.", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                    sku = Utilities.GenerateSku();
                }
            }

            return sku;
        }

        /// <summary>
        /// This method checks validations for the barcode field.
        /// 
        /// Barcode empty is allowed, however, if not empty then
        /// it will be checked for 12 digits and contains only 
        /// numbers or not.
        /// </summary>
        ///
        /// <param name="rowNumber">
        /// This param contains the rownumber for the excel sheet record.
        /// </param>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <param name="isVariantsPresent">
        /// The param isVariantsPresent is flag indicating whether item has
        /// variants or not..
        /// </param>
        /// 
        /// <returns>
        /// Barcode data to assign to any calling param.
        /// </returns>
        private string CheckValidationForBarcode(ItemData itemData, int rowNumber, bool isVariantsPresent)
        {
            string barcode = string.Empty;
            if (!itemData.Barcode.IsNullOrEmpty())
            {
                if (isVariantsPresent)
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 8, ErrorMessage = "Barcode should not be provided when attributes and values exist.", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                }
                else
                {
                    if (itemData.Barcode.Length.Equals(12))
                    {
                        if (!Regex.IsMatch(itemData.Barcode, AppStrings.AllowNumericOnly))
                        {
                            ErrorModelList.Add(new ErrorModel { ErrorTypeId = 8, ErrorMessage = "Barcode must be exactly 12 numeric digits.", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                        }
                        else
                        {
                            barcode = itemData.Barcode;
                        }
                    }
                    else
                    {
                        ErrorModelList.Add(new ErrorModel { ErrorTypeId = 8, ErrorMessage = "Barcode must be exactly 12 numeric digits.", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                    }
                }
            }
            return barcode;
        }



        /// <summary>
        /// This method checks for the duplicate attribute inserted by
        /// the user in the excel sheet or not.
        /// 
        /// If duplicated attribute names are found, then validations 
        /// flag will be false other wise true.
        /// </summary>        
        /// 
        /// <param name="rowNumber">
        /// This param contains the rownumber for the excel sheet record.
        /// </param>
        /// 
        /// <param name="itemData">
        /// The param itemData is the record fetched from excel sheet.
        /// </param>
        /// 
        /// <returns>
        /// True : If attribute are valid.
        /// False: If attribute are not valid.
        /// </returns>
        private bool CheckForDuplicateAttributeName(ItemData itemData, int rowNumber)
        {
            bool status = true;
            List<string> attributeNameList =
            [
                itemData.Attribute1,
                itemData.Attribute2,
                itemData.Attribute3,
                itemData.Attribute4,
                itemData.Attribute5,
                itemData.Attribute6,
                itemData.Attribute7,
                itemData.Attribute8,
                itemData.Attribute9,
                itemData.Attribute10,
            ];
            List<string> attributeValues =
            [
                itemData.Attribute1Values,
                itemData.Attribute2Values,
                itemData.Attribute3Values,
                itemData.Attribute4Values,
                itemData.Attribute5Values,
                itemData.Attribute6Values,
                itemData.Attribute7Values,
                itemData.Attribute8Values,
                itemData.Attribute9Values,
                itemData.Attribute10Values,
            ];
            var lowerCaseArr = attributeNameList.Where(s => !string.IsNullOrWhiteSpace(s))
                              .Select(s => s.ToLower())
                              .ToList();

            // Check for duplicates
            var duplicates = lowerCaseArr.GroupBy(s => s)
                                         .Where(group => group.Count() > 1)
                                         .Select(group => group.Key);

            if (duplicates.Any())
            {
                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 9, ErrorMessage = "Duplicate attribute names are not allowed. ", RowNumber = rowNumber, BackgroundColorIndex = GetOrangeIndex() });
                status = false;
            }
            return status;
        }

        /// <summary>
        /// This method is bound with the Next button of the dialog.
        /// 
        /// This method will launch the second screen of the dialog.
        /// 
        /// Also here, the first screen flag is changing which will 
        /// set the Step wizard to go for second step.
        /// 
        /// this method is responsible for the excel data processing 
        /// and user will see the next screen with processed data from
        /// the provided excel.
        /// </summary>
        private async Task OnClickOfNextButton()
        {
            if (IsUserOnFirstPage)
            {
                await IsBusyFor(async () =>
                {
                    await FetchItemDataFromExcelSheetData();
                    await FetchImportableItemList();
                    //OverwrittenItemDataList && ImportItemDataList are set in above method 
                    //Work on the issue in below method where edit is permission message showing in remarks column
                    await AddErrorForMissingCreateOrEditItemPermission();
                    await AddDuplicateSkippedItemsErrorModel();
                    await AddMissingGreenErrorModel();
                    await GetDownloadReportStream();
                    IsUserOnFirstPage = false;
                    await InvokeAsync(StateHasChanged);
                });
            }
            else
            {
                await MapExcelSheetDataToItemModel();
            }
        }

        private async Task AddErrorForMissingCreateOrEditItemPermission() {
            if (!HasItemCreatePermission) { 
               ImportableItemDataList.ForEach(itemData => {
                    int rowNumber = GetRowNumberSearch(itemData);
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 12, ErrorMessage = "Permission to Create Item is not available.",
                        BackgroundColorIndex = GetRedIndex(),
                        RowNumber = rowNumber });
                });
            }

            if(!HasItemEditPermission) {
                RemoteOverwrittenItemDataList.ForEach(itemData => {
                    List<int> rowNumber = GetRowNumberSearchByNameSKU(itemData);
                    rowNumber.ForEach(rowNumber => {
                        ErrorModelList.Add(new ErrorModel
                        {
                            ErrorTypeId = 13,
                            ErrorMessage = "Permission to Edit Item is not available.",
                            BackgroundColorIndex = GetRedIndex(),
                            RowNumber = rowNumber
                        });
                    });
                });
            }
            await Task.CompletedTask;
        }


        public int GetCreateItemCount() => HasItemCreatePermission ? ImportableItemDataList.Count : default;

        public int GetEditItemCount() => HasItemEditPermission ? RemoteOverwrittenItemDataList.Count : default;

        private List<ErrorModel> GetLegends()
        {
            List<ErrorModel> legends = new List<ErrorModel>();
            /* legends.Add(new ErrorModel() { 
             BackgroundColorIndex = GetGreenIndex(),
             ErrorMessage = "Item is ready for import without any issues.",
             RowNumber = 0
            });*/
            legends.Add(new ErrorModel()
            {
                BackgroundColorIndex = GetOrangeIndex(),
                ErrorMessage = "Item can be imported, but some fields require attention.",
                RowNumber = 0
            });
            legends.Add(new ErrorModel()
            {
                BackgroundColorIndex = GetRedIndex(),
                ErrorMessage = "Item cannot be imported.",
                RowNumber = 1
            });
            return legends;
        }

        private async Task AddMissingGreenErrorModel()
        {
            await Task.Run(() =>
            {
                List<int> missingItemsIndex = new List<int>();
                for (int x = 1; x <= lineNumberCount; x++)
                {
                    if (!ErrorModelList.Exists((item) => item.RowNumber == x))
                    {
                        missingItemsIndex.Add(x);
                    }
                }
                missingItemsIndex.ForEach((index) =>
                {
                    ErrorModelList.Add(new ErrorModel { ErrorTypeId = 0, ErrorMessage = "Successful", BackgroundColorIndex = null, RowNumber = index });
                });
            });
        }

        private async Task GetDownloadReportStream()
        {
            await Task.Run(() =>
            {

                DownloadStream = Cloner.EditXlsxWithColumnAndStyle(EditedStream, 0, 0, ErrorModelList, addColumnAt: 0, newColumnHeader: "Remarks", GetLegends()) as MemoryStream;
            });
        }


        /// <summary>
        /// This method is bound with the previous button in the UI.
        /// 
        /// This method will set the First page flag to true marking
        /// the UI as first page.
        /// </summary>
        private void OnClickOfPreviousButton()
        {
            ResetImportableItems();
            IsUserOnFirstPage = true;
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method maps the filtered data to the ItemInventory instance.
        /// 
        /// The data in mapped list will be used to save the items.
        /// 
        /// </summary>
        /// <returns></returns>
        private async Task MapExcelSheetDataToItemModel()
        {
            List<ItemModel> addItemModelList = new List<ItemModel>();
            List<ItemModel> updateItemModelList = new List<ItemModel>();
            await Task.Run(async () =>
            {
                //Allow Create Item only if user has a Item Create Permission.
                if (HasItemCreatePermission && !ImportableItemDataList.IsEmpty())
                {
                    foreach (var itemData in ImportableItemDataList)
                    {
                            var itemModel = await BindDataInItemModel(itemData);
                            addItemModelList.Add(itemModel);
                    }
                }
                    
                //Allow Edit Item only if user has a Item Edit Permission.
                if (HasItemEditPermission && RemoteOverwrittenItemDataList.Count > 0)
                {
                    foreach (var itemData in RemoteOverwrittenItemDataList)
                    {
                            var itemModel = await BindDataInItemModel(itemData);
                            itemModel.ItemId = itemData.Id;
                            updateItemModelList.Add(itemModel);
                    }
                }
            });

            MudDialog.Close(Tuple.Create(addItemModelList, updateItemModelList));
        }

        private async Task<ItemModel> BindDataInItemModel(ItemData itemData)
        {
            var unit = UnitList.FirstOrDefault(unit => $"{unit.Name} - {unit.Abbreviation}".Equals(itemData.Unit, StringComparison.OrdinalIgnoreCase));
            var defaultUnit = UnitList.FirstOrDefault(unit => unit.Default);
            var category = CategoryList.FirstOrDefault(category => category.Name.ToLower().Equals(itemData.Category.ToLower(), StringComparison.OrdinalIgnoreCase));
            var defaultCategory = CategoryList.FirstOrDefault(category => category.Default);
            var brand = BrandList.FirstOrDefault(brand => brand.Name.ToLower().Equals(itemData.Brand, StringComparison.OrdinalIgnoreCase));
            var merchant = MerchantList.FirstOrDefault(merchant => merchant.MerchantName.ToLower().Equals(itemData.Merchant, StringComparison.OrdinalIgnoreCase));
            var taxClass = TaxClassList.FirstOrDefault(tax => tax.Name.ToLower().Equals(itemData.TaxClass.ToLower(), StringComparison.OrdinalIgnoreCase));
            var defaultTaxClass = TaxClassList.FirstOrDefault(tax => tax.Default);

            var attributes = await GetAttributesAndValuesForItem(itemData);

            ItemModel itemModel = new ItemModel();
            itemModel.Name = itemData.ItemName;
            itemModel.Description = itemData.ItemDescription;
            itemModel.UnitId = unit != null ? unit.UnitId : defaultUnit.UnitId;
            itemModel.UnitName = unit != null ? unit.Name : defaultUnit.Name;
            itemModel.UnitAbbreviation = unit != null ? unit.Abbreviation : defaultUnit.Abbreviation;
            itemModel.CategoryId = category != null ? category.CategoryId : defaultCategory.CategoryId;
            itemModel.CategoryName = category != null ? category.Name : defaultCategory.Name;
            itemModel.BrandId = brand != null ? brand.BrandId : string.Empty;
            itemModel.Taxable = false;
            itemModel.BrandName = brand != null ? brand.Name : string.Empty;
            itemModel.Taxable = GetTaxableItemEnableOrNot(itemData);
            itemModel.TaxClassId = itemModel.Taxable ? (taxClass != null ? taxClass.TaxClassId : defaultTaxClass?.TaxClassId ?? string.Empty) : string.Empty;
            itemModel.AdditionalInfo = itemData.AdditionalInfo;
            itemModel.Active = true;
            itemModel.VariablePrice = GetVariablePriceEnableOrNot(itemData);
            itemModel.Price = Utilities.GetFormatedDecimalPrice(decimal.TryParse(itemData.ItemPrice, out var price) ? price : 0) ?? default;
            itemModel.TrackInventory = !itemData.TotalQuantity.IsNullOrEmpty();
            itemModel.Quantity = attributes.IsNullOrEmpty() ? (int.TryParse(itemData.TotalQuantity, out var quantity) ? quantity : null) : null;
            itemModel.ReorderPoint = attributes.IsNullOrEmpty() ? (int.TryParse(itemData.ReorderPoint, out var reorder) ? reorder : null) : null;
            itemModel.ImageIds = [];
            itemModel.MerchantKey = merchant != null ? merchant.MerchantKey : string.Empty;
            itemModel.MerchantName = merchant != null ? merchant.MerchantName : string.Empty;
            itemModel.Sku = attributes.IsNullOrEmpty() ? (itemData.SKU.IsNullOrEmpty() ? Utilities.GenerateSku() : itemData.SKU) : string.Empty;
            itemModel.Barcode = itemData.Barcode;
            itemModel.Attributes = attributes;
            itemModel.ItemAttributes = await GetItemVariants(itemData, attributes);
            itemModel.AllowNote = (itemData.AllowItemNote == "true");

            return itemModel;
        }

        private bool GetVariablePriceEnableOrNot(ItemData itemData)
        {
            var data = itemData.VariablePrice;
            if (string.IsNullOrWhiteSpace(data))
            {
                return false;
            }
            char firstChar = char.ToLowerInvariant(data.Trim()[0]);
            return firstChar == 'y' || firstChar == 't';
        }

        /// <summary>
        /// Determines whether the imported item should be treated as taxable based on the raw
        /// string value in the imported sheet.
        /// Use:
        /// - Evaluates the first non-whitespace character of <c>itemData.Taxable</c> and
        ///   returns <c>true</c> when it starts with 'y' or 't' (case-insensitive), otherwise <c>false</c>.
        /// Called from:
        /// - <c>BindDataInItemModel(ItemData)</c> when mapping an imported <c>ItemData</c> to an <c>ItemModel</c>
        ///   as part of the import flow (called from <c>MapExcelSheetDataToItemModel()</c>).
        /// </summary>
        /// <param name="itemData">The imported item row data whose <c>Taxable</c> field will be evaluated.</param>
        /// <returns>
        /// A <see cref="bool"/> indicating whether the item is taxable:
        /// - <c>true</c> if the first character of <c>itemData.Taxable</c> (after trimming) is 'y' or 't' (case-insensitive).
        /// - <c>false</c> if the field is null/empty or does not start with 'y'/'t'.
        /// </returns>
        private bool GetTaxableItemEnableOrNot(ItemData itemData)
        {
            var data = itemData.Taxable;
            if (string.IsNullOrWhiteSpace(data))
            {
                return false;
            }
            char firstChar = char.ToLowerInvariant(data.Trim()[0]);
            return firstChar == 'y' || firstChar == 't';
        }

        private async Task<List<ItemAttributeModel>?> GetItemVariants(ItemData? itemData, Dictionary<string, List<string>> attributes)
        {
            if (attributes.Count == 0)
            {
                return null;
            }
            List<ItemAttributeModel> result = new List<ItemAttributeModel>();
            await Task.Run(() =>
            {
                int number;
                decimal price;
                result = GenerateVariantsList(attributes);
                foreach (var variants in result)
                {
                    if (variants.Attributes != null && variants.Attributes.Any())
                    {
                        if (int.TryParse(itemData.TotalQuantity, out number))
                        {
                            variants.Quantity = itemData.TotalQuantity.IsNullOrEmpty() ? null : int.Parse(itemData.TotalQuantity);
                        }
                        else
                        {
                            variants.Quantity = null;
                        }

                        if (int.TryParse(itemData.ReorderPoint, out number))
                        {
                            variants.ReorderPoint = itemData.ReorderPoint.IsNullOrEmpty() ? null : int.Parse(itemData.ReorderPoint);
                        }
                        else
                        {
                            variants.ReorderPoint = null;
                        }
                        variants.Price = null; //<- Here price is set to null as there is no provision in excel to set variant price. The default price will be initially null.
                        variants.Sku = Utilities.GenerateSku();
                    }
                }
            });
            return result.Count > 0 ? result : null;
        }

        /// <summary>
        /// This method will create the attribute and list of values from the 
        /// excel fetched and filtered data.
        /// 
        /// This data is used to generate the variants.
        /// </summary>
        /// <param name="itemData"></param>
        /// <returns></returns>
        private async Task<Dictionary<string, List<string>>> GetAttributesAndValuesForItem(ItemData itemData)
        {
            var attributes = new Dictionary<string, List<string>>();
            await Task.Run(() =>
            {
                List<string> attributeNames = new List<string>
                {
                    itemData.Attribute1,
                    itemData.Attribute2,
                    itemData.Attribute3,
                    itemData.Attribute4,
                    itemData.Attribute5,
                    itemData.Attribute6,
                    itemData.Attribute7,
                    itemData.Attribute8,
                    itemData.Attribute9,
                    itemData.Attribute10,
                };
                List<string> attributeValues = new List<string>
                {
                    itemData.Attribute1Values,
                    itemData.Attribute2Values,
                    itemData.Attribute3Values,
                    itemData.Attribute4Values,
                    itemData.Attribute5Values,
                    itemData.Attribute6Values,
                    itemData.Attribute7Values,
                    itemData.Attribute8Values,
                    itemData.Attribute9Values,
                    itemData.Attribute10Values,
                };
                for (int i = 0; i < attributeNames.Count; i++)
                {
                    if (!string.IsNullOrEmpty(attributeNames[i]) && !string.IsNullOrEmpty(attributeValues[i]))
                    {
                        string[] values = attributeValues[i].Trim(',').Split(",");
                        for (int j = 0; j < values.Length; j++)
                        {
                            values[j] = values[j].Trim();
                        }
                        attributes[attributeNames[i]] = values.ToList();
                    }
                }
            });
            return attributes;
        }

        /// <summary>
        /// This method checks whether category provided in the category matches
        /// with the category in system.
        /// 
        /// If so, then category is persisted. otherwise the default value for the 
        /// category will be chosen.
        /// </summary>
        /// 
        /// <param name="category">
        /// User inserted category in excel sheet
        /// </param>
        /// 
        /// <returns>
        /// returns same category if exist but if not provides the default category.
        /// </returns>
        private async Task<string> GetCategoryForItem(string category)
        {
            string categoryName = string.Empty;
            await Task.Run(() =>
            {
                if (CategoryList.Exists(item => item.Name.ToLower() == category.ToLower()))
                {
                    categoryName = category;
                }
                else
                {
                    categoryName = CategoryList.FirstOrDefault(Item => Item.Default == true)?.Name ?? string.Empty;
                }
            });
            return categoryName;
        }

        /// <summary>
        /// This method is placeholder for the merchant. 
        /// 
        /// As of now it is returning the same merchant.
        /// </summary>
        /// <param name="merchant"></param>
        /// <returns></returns>
        private async Task<string> GetMerchantForItem(string merchant)
        {
            var merchantData = string.Empty;//Utilities.GetMerchantList().FirstOrDefault(item => item.Name.ToLower().Equals(merchant.ToLower()))?.Name ?? string.Empty;
            return merchantData;
        }

        /// <summary>
        /// This method checks whether unit provided in the unit matches
        /// with the unit in system.
        /// 
        /// If so, then unit is persisted. otherwise the default value for the 
        /// unit will be chosen.
        /// </summary>
        /// 
        /// <param name="unit">
        /// User inserted unit in excel sheet
        /// </param>
        /// 
        /// <returns>
        /// returns same unit if exist but if not provides the default unit.
        /// </returns>
        private async Task<string> GetUnitForItem(string unit)
        {
            string unitName = string.Empty;
            await Task.Run(() =>
            {
                Console.WriteLine($"Here is the list : {System.Text.Json.JsonSerializer.Serialize<List<UnitModel>>(UnitList)}");
                if (UnitList.Exists(item => ($"{item.Name} - {item.Abbreviation}").ToLower().Equals(unit.Trim().ToLower())))
                {
                    unitName = unit;
                }
                else
                {
                    unitName = UnitList.FirstOrDefault(Item => Item.Default == true)?.Name ?? string.Empty;
                }
            });
            return unitName;
        }

        /// <summary>
        /// This method checks the provided brand exist or not.
        /// 
        /// If brand exist, then it will pertain the data. else
        /// it will provide the empty string.
        /// </summary>
        /// <param name="brand"></param>
        /// <returns></returns>
        private async Task<string> GetBrandForItem(string brand)
        {
            string brandName = string.Empty;
            await Task.Run(() =>
            {
                if (BrandList.Exists(item => item.Name.ToLower() == brand.ToLower()))
                {
                    brandName = brand;
                }
            });
            return brandName;
        }

        /// <summary>
        /// This method is responsible for creating the variants from 
        /// provided attributes and values.
        /// 
        /// This method will be called in the Add Item flow or in case
        /// if user has either added or removed any attribute, then this
        /// method will be called to create the new variants from provided
        /// attribute and values.
        /// </summary>
        /// <returns>Awaitable Task</returns>
        private async Task<List<VariantsList>?> PrepareVariantsFromAttributeAndValues(ItemData item, List<AttributesAndValue> attributesAndValues)
        {
            List<VariantsList> result = new List<VariantsList>();
            if (attributesAndValues.Count == 0)
            {
                return null;
            }
            await Task.Run(async () =>
            {
                int number;
                attributesAndValues?.ForEach(item => item.AttributeName = item.AttributeName.IsNullOrEmpty() ? Guid.NewGuid().ToString("N") : item.AttributeName);
                result = Utilities.GenerateVariantsList((attributesAndValues ?? []).Clone());

                /*if (result.Count > 500)
                {
                    await ShowDialog(Strings.VariantLimitDialogTitle, Strings.VariantLimitDialogMsg, false, Strings.VariantLimitDialogBtnTxt, null);
                }*/

                foreach (var variants in result)
                {
                    if (!variants.Attributes.IsNullOrEmpty())
                    {
                        variants.VariantName = $"{item.ItemName} ({string.Join("-", variants.Attributes.Select(v => v.Value))})";
                        //variants.VariantId = Guid.NewGuid().ToString("N");
                        if (int.TryParse(item.TotalQuantity, out number) && int.TryParse(item.TotalQuantity, out number))
                        {
                            variants.Quantity = item.TotalQuantity.IsNullOrEmpty() ? null : int.Parse(item.TotalQuantity);
                            variants.ReorderPoint = item.ReorderPoint.IsNullOrEmpty() ? null : int.Parse(item.ReorderPoint);
                        }
                        else
                        {
                            variants.Quantity = null;
                            variants.ReorderPoint = null;
                        }
                    }
                }
            });
            return result.Count > 0 ? result : null;
        }

        public List<ItemAttributeModel> GenerateVariantsList(Dictionary<string, List<string>> attributesAndValues)
        {
            List<ItemAttributeModel> variantsList = new List<ItemAttributeModel>();
            List<string> currentCombination = new List<string>();

            void Combine(int depth)
            {
                if (depth == attributesAndValues.Count)
                {
                    ItemAttributeModel variantList = new ItemAttributeModel
                    {
                        Attributes = currentCombination.Select((value, index) => new KeyValuePair<string, string>(attributesAndValues.ElementAt(index).Key, value)).ToDictionary()
                    };
                    variantsList.Add(variantList);
                    return;
                }

                foreach (var value in attributesAndValues.ElementAt(depth).Value)
                {
                    currentCombination.Add(value);
                    Combine(depth + 1);
                    currentCombination.RemoveAt(currentCombination.Count - 1);
                }
            }
            Combine(0);
            return variantsList;
        }


        private async Task AddDuplicateSkippedItemsErrorModel()
        {
            await Task.Run(() =>
            {
                DuplicateItemDataList.ForEach(item =>
                {
                    var rowNumber = GetRowNumberSearch(item);
                    Console.WriteLine("DuplicateItemDataList==>RowNumber" + rowNumber);
                    /*if (!ErrorModelList.Exists(error => error.RowNumber == rowNumber))
                    {*/
                    ErrorModelList.Add(new ErrorModel
                    {
                        ErrorTypeId = 10,
                        ErrorMessage = $"Item '{item.ItemName}' is exist in sheet.",
                        BackgroundColorIndex = GetRedIndex(),
                        RowNumber = rowNumber
                    });
                    //}
                });

                RemoteSkippedItemDataList.ForEach(item =>
                {
                    var rowNumber = GetRowNumberSearch(item);
                    Console.WriteLine("RemoteSkippedItemDataList==>RowNumber" + rowNumber);
                    ErrorModelList.Add(new ErrorModel
                    {
                        ErrorTypeId = 11,
                        ErrorMessage = $"Item '{item.ItemName}' is skipped because it is duplicate in the Item Master.",
                        BackgroundColorIndex = GetRedIndex(),
                        RowNumber = rowNumber

                    });
                });
                
                RemoteOverwrittenInActiveItemDataList.ForEach(item =>
                {
                    var rowNumber = GetRowNumberSearch(item);
                    Console.WriteLine("RemoteSkippedItemDataList==>RowNumber" + rowNumber);
                    ErrorModelList.Add(new ErrorModel
                    {
                        ErrorTypeId = 13,
                        ErrorMessage = $"Item '{item.ItemName}' is skipped because it is not active in the Item Master.",
                        BackgroundColorIndex = GetRedIndex(),
                        RowNumber = rowNumber
                    });
                    
                });
            });
        }

        /// <summary>
        /// Fetches the importable item list by filtering out duplicates and newly created items.
        /// </summary>
        private async Task FetchImportableItemList()
        {
            ImportableItemDataList.Clear();
            await Task.Run(async () =>
            {
                //---- processing sku duplicate replacement ----//
                var dataList = ItemDataList.Clone();
                var updatedItemDataList = ItemDataList.Select(item =>
                {
                    var matchingItem = dataList.FirstOrDefault(data => data.SKU == item.SKU);
                    if (matchingItem != null && matchingItem.ItemName != item.ItemName)
                    {
                        item.SKU = Utilities.GenerateSku();
                    }
                    var matchingBarcodeItem = dataList.FirstOrDefault(data => data.Barcode == item.Barcode);
                    if (matchingBarcodeItem != null && matchingBarcodeItem.ItemName != item.ItemName)
                    {
                        item.Barcode = string.Empty;
                    }
                    return item;
                }).ToList();

                ItemDataList.Clear();
                ItemDataList.AddRange(updatedItemDataList);

                //---- processing locally through excel processed data ----//
                for (int i = 0; i < ItemDataList.Count; i++)
                {
                    var item = ItemDataList[i];
                    if (ImportableItemDataList.Count == 0)
                    {
                        ImportableItemDataList.Add(item);
                    }
                    else
                    {
                        if (ImportableItemDataList.Exists(data => data.ItemName.ToLower() == item.ItemName.ToLower()))
                        {
                            if (IsSkipDuplicates)
                            {
                                SkippedItemDataList.Add(item);
                            }
                            else
                            {
                                var index = ImportableItemDataList.FindIndex(data => data.ItemName.ToLower() == item.ItemName.ToLower());
                                if (!OverwrittenItemDataList.Exists(data => data.ItemName.ToLower() == item.ItemName.ToLower()))
                                {
                                    OverwrittenItemDataList.Add(ImportableItemDataList[index].Clone());
                                }
                                ImportableItemDataList.RemoveAt(index);
                                ImportableItemDataList.Add(item);
                            }
                        }
                        else
                        {
                            ImportableItemDataList.Add(item);
                        }
                    }

                    bool isItemDuplicated = false;
                    var tempDuplicateList = new List<ItemData>();
                    for (int j = i + 1; j < ItemDataList.Count; j++)
                    {
                        var itemData = ItemDataList[j];
                        if (item.Id == itemData.Id)
                        {
                            continue;
                        }
                        else
                        {
                            if (item.ItemName.ToLower() == itemData.ItemName.ToLower())
                            {
                                isItemDuplicated = true;
                                if (DuplicateItemDataList.FirstOrDefault(data => data.Id == itemData.Id) == null)
                                {
                                    if (IsSkipDuplicates)
                                    {
                                        DuplicateItemDataList.Add(itemData);
                                    }
                                    else
                                    {
                                        DuplicateItemDataList.Add(item);
                                    }
                                }
                            }
                        }
                    }
                }

                //---- processing through API ----//
                var importableItems = ImportableItemDataList.Clone();

                for (int i = 0; i < importableItems.Count; i++)
                {
                    var item = importableItems[i];

                    //---- Remote Item Check... ----//
                    ResponseWrapper<List<ItemInfoModel>> remoteItem = await TerminalData.DataApi.ItemSearch(new ItemSearchRequest()
                    {
                        SearchBy = $"\"{item.ItemName}\"",
                        SearchType = ItemSearchType.Name,
                        IncludeInactive = true,
                    });
                    if (remoteItem != null && remoteItem.IsSuccess && remoteItem.Data != null)
                    {
                        var existingItemOnRemoteData = remoteItem.Data.FirstOrDefault(data => data.Name.ToLower().Equals(item.ItemName.ToLower()));
                        if (existingItemOnRemoteData != null)
                        {
                            var removeItem = ImportableItemDataList.FirstOrDefault(data => data.ItemName == existingItemOnRemoteData.Name) ?? new ItemData();
                            if (!removeItem.ItemName.IsNullOrEmpty())
                            {
                                ImportableItemDataList.Remove(removeItem);
                            }
                            if (IsSkipDuplicates)
                            {
                                RemoteSkippedItemDataList.Add(item);
                            }
                            else
                            {
                                item.Id = existingItemOnRemoteData.ItemId;
                                RemoteOverwrittenItemDataList.Add(item);
                                if (!existingItemOnRemoteData.Active)
                                {
                                    var localItemExistingInRemote = ItemDataList.FirstOrDefault(itemData => itemData.ItemName == existingItemOnRemoteData.Name);
                                    if (localItemExistingInRemote != null)
                                    {
                                        RemoteOverwrittenInActiveItemDataList.Add(localItemExistingInRemote);
                                    }
                                }
                            }
                        }
                    }
                }

                await CheckForSkuAndBarcodeDuplicateInList(ImportableItemDataList);
                await CheckForSkuAndBarcodeDuplicateInList(RemoteOverwrittenItemDataList);


                Console.Write($"IMPORT => {ImportableItemDataList.Count}"); // total items ready to be imported.
                Console.Write($"IMPORT Remote skip => {RemoteSkippedItemDataList.Count}"); // total items ready to be imported.
                Console.Write($"IMPORT => {SkippedItemDataList.Count}");
                Console.Write($"IMPORT Remote overwrite => {RemoteOverwrittenItemDataList.Count}");
                Console.Write($"IMPORT => {OverwrittenItemDataList.Count}");
            });
        }

        /// <summary>
        /// This method checks for the SKU and barcode from the given list and
        /// checks the values on API whether they already exist with some other
        /// item or not.
        ///
        /// This method is made generalised because SKU and Barcode needs to be
        /// checked for ImportableItems and Items which are overwritten.
        /// </summary>
        ///
        /// <param name="list">
        /// This param contains the List of ItemData which is extracted and processed
        /// from the excel data.
        /// </param>
        ///
        /// <returns>
        /// This is awaitable method.
        /// </returns>
        private async Task CheckForSkuAndBarcodeDuplicateInList(List<ItemData> list)
        {
            var importableItems = list.Clone();
            for (int i = 0; i < importableItems.Count; i++)
            {
                var item = importableItems[i];
                //---- Remote SKU check... ----//
                await CheckForSkuDuplicateWithRemote(item, list, i);
                //---- Remote Barcode check... ----//
                await CheckForBarcodeDuplicateWithRemote(item, list, i);
            }
        }

        /// <summary>
        /// This method is called to verify the duplication in SKU field.
        ///
        /// ItemSearchDetail API is used to search an item through either
        /// SKU or Barcode.
        ///
        /// This method is called from the loop running for the list param.
        ///
        /// If SKU already exist with some other item, then provided value in
        /// Excel for SKU will be overwritten with Auto generated SKU value.
        ///
        /// An error log will be registered for the same.
        /// </summary>
        ///
        /// <param name="item">
        /// This param contains ItemData, a single record containing the item
        /// details.
        /// </param>
        ///
        /// <param name="list">
        /// This param contains the list from which single item was sent. any
        /// changes or modifications will be performed in this list and same will
        /// be reflected to the calling method.
        /// </param>
        ///
        /// <param name="index">
        /// This param contains the index of the list.
        /// </param>
        ///
        /// <returns>
        /// This method has await task.
        /// </returns>
        private async Task CheckForSkuDuplicateWithRemote(ItemData item, List<ItemData> list, int index)
        {
            await Task.Run(async () =>
            {
                if (!item.SKU.IsNullOrEmpty())
                {
                    ResponseWrapper<List<ItemModel>> itemOnRemoteForSku = await TerminalData.DataApi.ItemSearchDetail(new ItemSearchRequest() { SearchBy = item.SKU });
                    if (itemOnRemoteForSku != null && itemOnRemoteForSku.IsSuccess && itemOnRemoteForSku.Data != null && itemOnRemoteForSku.Data.Count > 0)
                    {
                        var itemWithMatchingSku = itemOnRemoteForSku.Data.FirstOrDefault(data => data.Sku.Equals(item.SKU, StringComparison.OrdinalIgnoreCase));
                        if (itemWithMatchingSku != null)
                        {
                            if (!list[index].IsAnyVariantDataPresent() && !list[index].SKU.IsNullOrEmpty() && !itemWithMatchingSku.Name.Equals(list[index].ItemName, StringComparison.OrdinalIgnoreCase))
                            {
                                list[index].SKU = Utilities.GenerateSku();
                                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 12, ErrorMessage = "The SKU is not unique and has been auto-generated.", RowNumber = GetRowNumberSearch(item), BackgroundColorIndex = GetOrangeIndex() });
                            }
                        }
                    }
                }
            });
        }

        /// <summary>
        /// This will search index of this data by comparing ID.
        /// </summary>
        /// <param name="data">ItemData to search for the index</param>
        /// <returns>index</returns>
        private int GetRowNumberSearch(ItemData data)
        {
            int index = 0;
            for (int i = 0; i < ExcelFetchedDataList.Count; i++)
            {
                var item = ExcelFetchedDataList[i];
                if (item.Id == data.Id)
                {
                    Console.WriteLine("Item Name" + data.ItemName);
                    index = i + 1; // +1 because row number starts from 1
                    break;
                }
            }
            return index;
        }

        /// <summary>
        /// This will search index of this data by comparing ID.
        /// </summary>
        /// <param name="data">ItemData to search for the index</param>
        /// <returns>index</returns>
        private List<int> GetRowNumberSearchByNameSKU(ItemData data)
        {
            List<int> index = new List<int>();

            for (int i = 0; i < ExcelFetchedDataList.Count; i++)
            {
                var item = ExcelFetchedDataList[i];
                if (item.ItemName == data.ItemName)
                {
                    Console.WriteLine("Item Name" + data.ItemName);
                    index.Add(i + 1); // +1 because row number starts from 1
                     ;
                }
            }
            return index;
        }

        /// <summary>
        /// This method is called to verify the duplication in SKU field.
        ///
        /// ItemSearchDetail API is used to search an item through either
        /// SKU or Barcode.
        ///
        /// This method is called from the loop running for the list param.
        ///
        /// If Barcode already exist with some other item, then provided value in
        /// Excel for Barcode will not be considered.
        ///
        /// An error log will be registered for the same.
        /// </summary>
        ///
        /// <param name="item">
        /// This param contains ItemData, a single record containing the item
        /// details.
        /// </param>
        ///
        /// <param name="list">
        /// This param contains the list from which single item was sent. any
        /// changes or modifications will be performed in this list and same will
        /// be reflected to the calling method.
        /// </param>
        ///
        /// <param name="index">
        /// This param contains the index of the list.
        /// </param>
        ///
        /// <returns>
        /// This method has await task.
        /// </returns>
        private async Task CheckForBarcodeDuplicateWithRemote(ItemData item, List<ItemData> list, int index)
        {
            await Task.Run(async () =>
            {
                if (!item.Barcode.IsNullOrEmpty())
                {
                    ResponseWrapper<List<ItemModel>> itemOnRemoteForBarcode = await TerminalData.DataApi.ItemSearchDetail(new ItemSearchRequest() { SearchBy = item.Barcode });
                    if (itemOnRemoteForBarcode != null && itemOnRemoteForBarcode.IsSuccess && itemOnRemoteForBarcode.Data != null && itemOnRemoteForBarcode.Data.Count > 0)
                    {
                        var itemWithMatchingBarcode = itemOnRemoteForBarcode.Data.FirstOrDefault(data => data.Barcode.Equals(item.Barcode, StringComparison.OrdinalIgnoreCase));
                        if (itemWithMatchingBarcode != null)
                        {
                            if (!list[index].IsAnyVariantDataPresent() && !list[index].Barcode.IsNullOrEmpty() && !itemWithMatchingBarcode.Name.Equals(list[index].ItemName, StringComparison.OrdinalIgnoreCase))
                            {
                                list[index].Barcode = string.Empty;
                                ErrorModelList.Add(new ErrorModel { ErrorTypeId = 8, ErrorMessage = "The Barcode is not unique and has been ignored.", RowNumber = GetRowNumberSearch(item), BackgroundColorIndex = GetOrangeIndex() });
                            }
                        }
                    }
                }
            });
        }
        /// <summary>
        /// This method checks for the allow note field whether it is empty or not
        /// 
        /// if the field is empty default will be true.
        /// </summary>
        /// 
        /// 
        /// <returns>
        /// True : If field is valid or default
        /// False: If field value is not valid.
        /// </returns>
        private string CheckValidationForAllowNote(ItemData item)
        {
            string allowNote = item.AllowItemNote?.ToString().Trim().ToLower() ?? string.Empty;

            // ---- If Allow Item Note is empty, set default true ----//
            if (string.IsNullOrEmpty(allowNote))
                return "false";

            char firstChar = allowNote[0];

            return firstChar switch
            {
                't' or 'y' => "true",
                'f' or 'n' => "false",
                _ => HandleInvalidAllowNoteValue(item)
            };

        }

        private string HandleInvalidAllowNoteValue(ItemData item)
        {
            ErrorModelList.Add(new ErrorModel
            {
                ErrorTypeId = 14,
                ErrorMessage = string.Format(Strings.MustStartWithYTNF, Strings.AllowItemNote), 
                RowNumber = GetRowNumberSearch(item),
                BackgroundColorIndex = GetOrangeIndex()
            });

            return "false";
        }

        /// <summary>
        /// This method will clear out all the ItemData list which are 
        /// used for the Import.
        /// 
        /// This is required as the new list will generate new values in
        /// importable list.
        /// </summary>
        private void ResetImportableItems()
        {
            ImportableItemDataList.Clear();
            InvalidItemDataList.Clear();
            SkippedItemDataList.Clear();
            RemoteSkippedItemDataList.Clear();
            RemoteOverwrittenItemDataList.Clear();
            RemoteOverwrittenInActiveItemDataList.Clear();
            OverwrittenItemDataList.Clear();
            DuplicateItemDataList.Clear();
            ItemDataList.Clear();
            ErrorModelList.Clear();
        }

        /// <summary>
        /// This method is bound with the cancel button of the dialog.
        /// 
        /// This method will close the dialog and will discard the any
        /// changes made the user so far.
        /// </summary>
        private async void OnClickOfCancelButton()
        {
            if (UploadedFileList != null && UploadedFileList.Count > 0)
            {
                var isKeepEditing = await ShowDialog(
                    Strings.ChangesNotSavedTitle,
                    Strings.ChangesNotSavedMsg,
                    true,
                    Strings.KeepEditing,
                    Strings.DiscardChanges
                );
                if (!isKeepEditing)
                {
                    MudDialog.Cancel();
                }
            }
            else
            {
                MudDialog.Cancel();
            }
        }


    }
    public class ItemData
    {
        public string Id { get; set; } = string.Empty;
        [RemoveLeadingQuote]
        public string ItemName { get; set; } = "";
        public string ItemDescription { get; set; } = "";
        public string ItemPrice { get; set; } = "";
        public string VariablePrice { get; set; } = "";
        public string AdditionalInfo { get; set; } = "";
        public string Category { get; set; } = "";
        public string Merchant { get; set; } = "";
        public string Unit { get; set; } = "";
        public string Brand { get; set; } = "";
        public string Taxable { get; set; } = "";
        public string TaxClass { get; set; } = "";
        public string TotalQuantity { get; set; }
        public string ReorderPoint { get; set; }
        public string SKU { get; set; } = "";
        public string Barcode { get; set; } = "";
        public string AllowItemNote { get; set; } = "";
        public string Attribute1 { get; set; } = "";
        public string Attribute1Values { get; set; } = "";
        public string Attribute2 { get; set; } = "";
        public string Attribute2Values { get; set; } = "";
        public string Attribute3 { get; set; } = "";
        public string Attribute3Values { get; set; } = "";
        public string Attribute4 { get; set; } = "";
        public string Attribute4Values { get; set; } = "";
        public string Attribute5 { get; set; } = "";
        public string Attribute5Values { get; set; } = "";
        public string Attribute6 { get; set; } = "";
        public string Attribute6Values { get; set; } = "";
        public string Attribute7 { get; set; } = "";
        public string Attribute7Values { get; set; } = "";
        public string Attribute8 { get; set; } = "";
        public string Attribute8Values { get; set; } = "";
        public string Attribute9 { get; set; } = "";
        public string Attribute9Values { get; set; } = "";
        public string Attribute10 { get; set; } = "";
        public string Attribute10Values { get; set; } = "";

        public bool IsObjectHasEmptyFields()
        {
            return string.IsNullOrEmpty(Id) &&
                string.IsNullOrEmpty(ItemName) &&
                string.IsNullOrEmpty(ItemDescription) &&
                string.IsNullOrEmpty(ItemPrice) &&
                string.IsNullOrEmpty(AdditionalInfo) &&
                string.IsNullOrEmpty(Category) &&
                string.IsNullOrEmpty(Merchant) &&
                string.IsNullOrEmpty(Unit) &&
                string.IsNullOrEmpty(Brand) &&
                string.IsNullOrEmpty(Taxable) &&
                string.IsNullOrEmpty(TaxClass) &&
                string.IsNullOrEmpty(TotalQuantity) &&
                string.IsNullOrEmpty(ReorderPoint) &&
                string.IsNullOrEmpty(SKU) &&
                string.IsNullOrEmpty(Barcode);
        }

        public bool IsAnyVariantDataPresent()
        {
            return !Attribute1.IsNullOrEmpty() ||
                !Attribute1Values.IsNullOrEmpty() ||
                !Attribute2.IsNullOrEmpty() ||
                !Attribute2Values.IsNullOrEmpty() ||
                !Attribute3.IsNullOrEmpty() ||
                !Attribute3Values.IsNullOrEmpty() ||
                !Attribute4.IsNullOrEmpty() ||
                !Attribute4Values.IsNullOrEmpty() ||
                !Attribute5.IsNullOrEmpty() ||
                !Attribute5Values.IsNullOrEmpty() ||
                !Attribute6.IsNullOrEmpty() ||
                !Attribute6Values.IsNullOrEmpty() ||
                !Attribute7.IsNullOrEmpty() ||
                !Attribute7Values.IsNullOrEmpty() ||
                !Attribute8.IsNullOrEmpty() ||
                !Attribute8Values.IsNullOrEmpty() ||
                !Attribute9.IsNullOrEmpty() ||
                !Attribute9Values.IsNullOrEmpty() ||
                !Attribute10.IsNullOrEmpty() ||
                !Attribute10Values.IsNullOrEmpty();
        }

        public void ClearAllAttributeAndValues()
        {
            Attribute1 = string.Empty;
            Attribute1Values = string.Empty;
            Attribute2 = string.Empty;
            Attribute2Values = string.Empty;
            Attribute3 = string.Empty;
            Attribute3Values = string.Empty;
            Attribute4 = string.Empty;
            Attribute4Values = string.Empty;
            Attribute5 = string.Empty;
            Attribute5Values = string.Empty;
            Attribute6 = string.Empty;
            Attribute6Values = string.Empty;
            Attribute7 = string.Empty;
            Attribute7Values = string.Empty;
            Attribute8 = string.Empty;
            Attribute8Values = string.Empty;
            Attribute9 = string.Empty;
            Attribute9Values = string.Empty;
            Attribute10 = string.Empty;
            Attribute10Values = string.Empty;
        }
    }

    public class AttributesModel
    {
        public string Attribute { get; set; }
        public string AttributeValues { get; set; }
    }

    public class ErrorModel
    {
        public int ErrorTypeId { get; set; }
        public string ErrorMessage { get; set; }
        public int RowNumber { get; set; }
        public short? BackgroundColorIndex { get; set; } = null;
    }

    public enum ErrorColor
    {
        Red,
        Orange
    }

}
