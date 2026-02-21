using Common.Utility.Models;
using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Models.Color;
using StoreInterface.Models.Screen;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.MockServices;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.CommonComponents.ScreenLayout;
using System.Text.Json;
using Common.Utility.Extensions;
using Exception = System.Exception;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Navigation;

namespace StoreUI.Pages.Pages.ScreenLayoutFeature
{
    public partial class AddDashboardLayout : AuthPageBase
    {
        [Inject] IDialogService? DialogService { get; set; }
        [Inject] NavigationManager? NavigationManager { get; set; }
        [Inject] IJSRuntime? JSRuntime { get; set; }
        [Inject] ISnackbar? Snackbar { get; set; }

        private Breakpoint? _pendingBreakpoint = null;

        private List<ColorModel> _colors = new();
        public List<ColorModel>? AvailableColors { get => _colors; }

        private bool IsErrorForProperName = false;
        private bool IsErrorForProperDescription = false;
        private string NameFieldValidationMessage = string.Empty;
        private string DescFieldValidationMessage = string.Empty;
        private List<int> RowsAndColumnList = new List<int>() { 1, 2, 3, 4, 5, 6 };
        public bool IsValidate { get; set; } = false;
        public bool IsItemCanBeDropped { get; set; } = true;
        public bool IsDragging { get; set; } = false;
        public bool IsSwapAllowed { get; set; } = false;
        public ElementReference divSection;
        public string WidthOfSideSheet = string.Empty;
        public bool DisableHeight = true;
        public bool DisableWidth = true;
        public double sliderHeight = 0.0;
        private bool IsFirstTime = true;
        private List<string> MissingScreenWidgets = new();

        private List<LayoutCopyOption<DeviceTypeScreenLayoutConfiguration>> AvailableDashboardLayoutsToCopyFrom = new();

        private List<LayoutCopyOption<DeviceTypeScreenLayoutConfiguration>> FilteredAvailableDashboardLayoutsToCopyFrom
        {
            get
            {
                var filtered = AvailableDashboardLayoutsToCopyFrom
                    .Where(copyLayout => copyLayout.LayoutId != DashboardLayoutDetailModel.ScreenLayoutId).ToList();

                var currentDashboardLayoutConfigs = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList ?? new();

                //Added the sort to the
                currentDashboardLayoutConfigs.Sort((p1, p2) => p1.DeviceType.CompareTo(p2.DeviceType));

                for (var index = currentDashboardLayoutConfigs.Count - 1; index >= 0; index--)
                {
                    var dashboardLayoutConfig = currentDashboardLayoutConfigs[index];
                    if (dashboardLayoutConfig.DeviceType == (int)CurrentSelectedDeviceTypeEnum)
                        continue;

                    string screenSizeName = string.Empty;

                    switch (dashboardLayoutConfig.DeviceType)
                    {
                        case (int)ScreenLayoutDeviceTypeEnum.Web:
                            screenSizeName = Strings.LargeSize;
                            break;
                        case (int)ScreenLayoutDeviceTypeEnum.Tablet:
                            screenSizeName = Strings.MediumSize;
                            break;
                        case (int)ScreenLayoutDeviceTypeEnum.Mobile:
                            screenSizeName = Strings.SmallSize;
                            break;
                    }

                    filtered.Insert(0, new LayoutCopyOption<DeviceTypeScreenLayoutConfiguration>
                    {
                        LayoutConfig = dashboardLayoutConfig,
                        LayoutId = DashboardLayoutDetailModel.ScreenLayoutId,
                        Name = $"{Strings.CurrentDashboardLayout} - {screenSizeName}",
                    });
                }

                return filtered;
            }
        }

        public List<string> UploadedImageIdsToBeDeleted { get; set; } = new ();

        private bool _isAuthInitialized;

        public double SliderHeight
        {
            get
            {
                return sliderHeight;
            }
            set
            {
                sliderHeight = value;
                UpdateSliderHeight();
            }
        }

        public double sliderWidth = 0.0;
        public double SliderWidth
        {
            get
            {
                return sliderWidth;
            }
            set
            {
                sliderWidth = value;
                UpdateSliderWidth();
            }
        }

        public Column? GetFirstSelectedCell()
        {

            var selectedCells = GetSelectedItems();
            if (selectedCells == null || selectedCells.Count > 1) return null;
            var item = selectedCells.FirstOrDefault();
            if (item == null) return null;
            var position = GetPosition(item.Item2.Identifier);
            if (position != null)
            {
                return GetConfigBaseDragModelOnCurrentTab()[position.x].Columns.Find((item) => item.column == position.y);
            }
            return null;
        }

        public Tuple<Column?, int>? GetFirstSelectedCellTuple()
        {

            var selectedCells = GetSelectedItems();
            if (selectedCells == null || selectedCells.Count > 1) return null;
            var item = selectedCells.FirstOrDefault();
            if (item == null) return null;
            var position = GetPosition(item.Item2.Identifier);
            if (position != null)
            {
                return Tuple.Create(GetConfigBaseDragModelOnCurrentTab()[position.x].Columns.Find((item) => item.column == position.y), position.x);
            }
            return null;
        }

        public async void UpdateSliderWidth()
        {
            await Task.Delay(1000);
            await Task.Run(async () =>
            {
                await Task.Delay(1000);
                var cell = GetFirstSelectedCellTuple();
                if (cell != null && cell.Item1 != null)
                {
                    //This is expected height and width of the block.
                    var totalWidthOfCell = AddWidgetBlockHeightWidth * double.Parse(cell.Item1.ColSpan);

                    var differenceWidth = 0.0;

                    cell.Item1.Width = sliderWidth;

                    differenceWidth = cell.Item1.Width - totalWidthOfCell;

                    var nextCol = cell.Item1.column; // Next Row  = 2

                    var currentRowModels = new List<DragModel>();

                    var IsLastColumn = cell.Item1.column + int.Parse(cell.Item1.ColSpan);

                    //Find the next/previous cell and update the its height now.
                    var nextRowCells = GetDragCellForSelectedColumn(cell.Item1.column + 1);

                    if (IsLastColumn != int.Parse(SelectedColumns))  //This means Item exist at below cells.
                    {
                        nextCol = nextCol + 1;

                        currentRowModels = GetDragCellForSelectedColumn(nextCol);
                        //Here we have to find out the next row and then reduce its height.
                        while (IsItemExist(currentRowModels) && nextCol > 0)
                        {
                            Console.WriteLine("In while loop for any row except last");
                            nextCol++;
                            currentRowModels = GetDragCellForSelectedColumn(nextCol);
                        }
                    }
                    else
                    {
                        nextCol = nextCol - 1; // Previous Column 
                        currentRowModels = GetDragCellForSelectedColumn(nextCol);
                        while (IsItemExist(currentRowModels) && nextCol > 0)
                        {
                            Console.WriteLine("In while loop for last row");
                            nextCol--;
                            currentRowModels = GetDragCellForSelectedColumn(nextCol);
                        }
                    }

                    currentRowModels?.ForEach((item) =>
                    {
                        //Here we have to update its height.
                        item.Columns.ForEach((column) =>
                        {
                            var columnWidth = AddWidgetBlockHeightWidth * double.Parse(column.ColSpan);
                            var expectedWidth = columnWidth - differenceWidth;
                            Console.WriteLine("Start========>");
                            Console.WriteLine("ColumnWidth" + columnWidth);
                            Console.WriteLine("DiffernceWidth" + differenceWidth);
                            Console.WriteLine("expectedToWidth" + expectedWidth);

                            if (expectedWidth > 0)
                            //Here are checking the expectedToReduceHeight should not be greater than the 50% of the column height
                            {
                                var minWidth = AddWidgetBlockHeightWidth * double.Parse(column.ColSpan) * 0.5;
                                Console.WriteLine("minHeight" + minWidth);
                                if (expectedWidth <= minWidth || expectedWidth > minWidth)
                                {
                                    column.Width = expectedWidth;
                                }
                            }
                        });
                        Console.WriteLine("End<========");
                    });

                    //Calculate the total width of the cells
                    await InvokeAsync(StateHasChanged);
                    DropContainer.Refresh();
                }
            });
        }

        public bool IsItemExist(List<DragModel>? currentRowModels)
        {
           // Console.WriteLine("!currentRowModels.Any()" + !currentRowModels.Any());
          //  Console.WriteLine("currentRowModels.All(item => item.columns == null || !item.columns.Any())" + currentRowModels.All(item => item.Columns == null || !item.Columns.Any()));
            return (currentRowModels == null || !currentRowModels.Any() || currentRowModels.All(item => item.Columns == null || !item.Columns.Any()));
        }

        public async void UpdateSliderHeight()
        {
            await Task.Run(async () =>
            {
                await Task.Delay(1000);
                var cell = GetFirstSelectedCellTuple();
                if (cell != null && cell.Item1 != null)
                {
                    //This is expected height and width of the block.
                    var totalWidthOfCell = AddWidgetBlockHeightWidth * double.Parse(cell.Item1.ColSpan);

                    var totalHeightOfCell = AddWidgetBlockHeightWidth * double.Parse(cell.Item1.RowSpan);

                    var differnceHeight = 0.0;

                    cell.Item1.Height = sliderHeight; //SliderHeight = 150;

                    differnceHeight = cell.Item1.Height - totalHeightOfCell;

                    var nextRow = cell.Item2 + 1; // Next Row  = 2

                    var currentRowModels = new List<DragModel>();

                    //Find the next/previous cell and update the its height now.
                    currentRowModels = GetDragCellForSelectedRow(nextRow);

                    var IsLastRow = cell.Item2 + int.Parse(cell.Item1.RowSpan);

                    if (IsLastRow == int.Parse(SelectedRows))  //This means Item exist at below cells.
                    {
                        nextRow = cell.Item2 - 1; // Previous Row 
                        currentRowModels = GetDragCellForSelectedRow(nextRow);

                        while (IsItemExist(currentRowModels) && nextRow > 0)
                        {
                            Console.WriteLine("In while loop for last row");
                            nextRow--;
                            currentRowModels = GetDragCellForSelectedRow(nextRow);
                        }
                    }
                    else
                    {
                        nextRow = cell.Item2 + 1;
                        Console.WriteLine("IsItemExist" + "True");
                        currentRowModels = GetDragCellForSelectedRow(nextRow);
                        //Here we have to find out the next row and then reduce its height.
                        while ((currentRowModels == null || !currentRowModels.Any() || currentRowModels.All(item => item.Columns == null || !item.Columns.Any())) && nextRow > 0)
                        {
                            Console.WriteLine("In while loop for any row except last");
                            nextRow++;
                            currentRowModels = GetDragCellForSelectedRow(nextRow);
                        }
                    }

                    currentRowModels?.ForEach((item) =>
                    {
                        //Here we have to update its height.
                        item.Columns.ForEach((column) =>
                        {
                            var columnHeight = AddWidgetBlockHeightWidth * double.Parse(column.RowSpan);
                            var expectedToHeight = columnHeight - differnceHeight;

                            if (expectedToHeight > 0)
                            //Here are checking the expectedToReduceHeight should not be greater than the 50% of the column height
                            {
                                var minHeight = AddWidgetBlockHeightWidth * double.Parse(column.RowSpan) * 0.5;
                                if (expectedToHeight <= minHeight)
                                {
                                    column.Height = expectedToHeight;
                                }
                                else if (expectedToHeight > minHeight)
                                {
                                    column.Height = (expectedToHeight);
                                }
                            }
                        });
                    });

                    //Calculate the total width of the cells
                    await InvokeAsync(StateHasChanged);
                    DropContainer.Refresh();
                }
            });
        }

        public List<DragModel>? GetDragCellForSelectedRow(int row)
        {
            return GetConfigBaseDragModelOnCurrentTab().FindAll((item) => int.Parse(item.Row) == row);
        }

        public List<DragModel> GetDragCellForSelectedColumn(int column)
        {
            return GetConfigBaseDragModelOnCurrentTab()
                      .Where(item => item.Columns.Any(cell => cell.column == column))
                      .Select(item => new DragModel
                      {
                          // Filter the cells to only include matching columns
                          Columns = item.Columns.Where(cell => cell.column == column).ToList()
                      }).ToList();
        }

        /// <summary>
        /// This bool is used to open or close the side sheet for the 
        /// Add widget feature.
        /// 
        /// This param is bound in the UI for the mud drawer.
        /// </summary>
        public bool IsSideDrawerOpen { get; set; }

        /// <summary>
        /// This text is bound with the search field in the add widget side sheet.
        /// 
        /// Upon entering the text in the field, this param will be updated with
        /// the searhc string.
        /// </summary>
        private string searchWidgetText = string.Empty;
        public string SearchWidgetText
        {
            get
            {
                return searchWidgetText;
            }
            set
            {
                searchWidgetText = value;
                if (searchWidgetText != string.Empty)
                {
                    UpdateListWithSearchedKeyWords();
                }
                else
                {
                    AddWidgetModelsList = MockWidgetDataProvider.GetDummyDataForAddWidgetSideSheet(AvailableColors,Utilities.GetFontSize());
                }
                InvokeAsync(StateHasChanged);
            }
        }

        public int GetMinHeight()
        {
            var cell = GetFirstSelectedCell();
            if (cell != null)
            {
                return AddWidgetBlockHeightWidth / 2;
            }
            return AddWidgetBlockHeightWidth / 2;
        }

        public int GetMinWidth()
        {
            var cell = GetFirstSelectedCell();

            if (cell != null)
            {
                return AddWidgetBlockHeightWidth / 2;
            }

            return AddWidgetBlockHeightWidth / 2;
        }

        public int GetMaxWidth()
        {
            var cell = GetFirstSelectedCell();

            if (cell != null)
            {
                var width = int.Parse(cell.ColSpan) * AddWidgetBlockHeightWidth;
                return width + AddWidgetBlockHeightWidth / 2;
            }
            return selectedColumns * AddWidgetBlockHeightWidth;
        }

        public int GetMaxHeight()
        {
            var cell = GetFirstSelectedCell();

            if (cell != null)
            {
                var height = int.Parse(cell.RowSpan) * AddWidgetBlockHeightWidth;
                return height + AddWidgetBlockHeightWidth / 2;
            }
            return selectedRows * AddWidgetBlockHeightWidth;
        }

        /// <summary>
        /// This param is used to identify whether widget dialog shall be 
        /// initiated with add flow or edit flow.
        /// 
        /// If this model's respective widget is not pre-configured, then
        /// it will be add flow otherwise edit.
        /// </summary>
        public ScreenLayoutDetailsModel ScreenLayoutDetailsModel { get; set; }

        /// <summary>
        /// This param contains value of height and the width set in the razor component
        /// for Added screen Layout block.
        /// </summary>
        private int AddWidgetBlockHeightWidth = 150;
        string[] errors = { };
        public MudDropContainer<ScreenLayoutDetailsModel> DropContainer;
        // public List<DragModel> _dragModels = new List<DragModel>();

        /// <summary>
        /// This method will check if any item selected and if selected then it does contains any widget if yes then false else true
        /// </summary>
        /// <returns>bool</returns>
        public bool IsItemSelected()
        {
            var selectedItems = GetSelectedItems();
            if (selectedItems == null) return false;
            return !(selectedItems.Any() && (selectedItems.FirstOrDefault((item) => item.Item2.IsItemSelected == true && !string.IsNullOrEmpty(item.Item2.WidgetName)) != null));
        }

        /// <summary>
        /// This param will Contain all the layouts of the screen in form of list
        /// from which user can copy.
        /// </summary>
        private CopyFromScreenLayout copyFromScreenLayout = new();
        public CopyFromScreenLayout CopyFromScreenLayout
        {
            get
            {
                return copyFromScreenLayout;
            }
            set
            {
                copyFromScreenLayout = value;
            }
        }

        /// <summary>
        /// This parameter is bound with UI for the Rows selection.
        /// 
        /// This param is updating based on the value present on the model.
        /// 
        /// When this param is getting updated, it also updates the values in list of model.
        /// which contains all the 3 list for respective device type.
        /// </summary>
        private int selectedRows = 1;
        public string SelectedRows
        {
            get
            {
                return selectedRows.ToString();
            }
            set
            {
                oldSelectedRow = selectedRows;
                selectedRows = int.Parse(value);
                if (selectedRows < oldSelectedRow)
                {
                    RemoveRows();
                }
                else
                {
                    InsertDragModels();
                }
                DisableSlider();
                UpdateRowsAndColumnInCurrentScreenLayout();
                ResetItemSelection();
            }
        }


        private int oldSelectedColumn = 0;
        private int oldSelectedRow = 0;

        /// <summary>
        /// This parameter is bound with UI for the Column selection.
        /// 
        /// This param is updating based on the value present on the model.
        /// 
        /// When this param is getting updated, it also updates the values in list of model.
        /// which contains all the 3 list for respective device type.
        /// </summary>
        private int selectedColumns = 1;
        public string SelectedColumns
        {
            get
            {
                return CurrentSelectedDeviceTypeEnum == ScreenLayoutDeviceTypeEnum.Mobile ? Strings.OneString : selectedColumns.ToString();
            }
            set
            {
                UpdateColumnsToOneForMobile();
                oldSelectedColumn = selectedColumns;
                selectedColumns = int.Parse(value);
                if (selectedColumns < oldSelectedColumn)
                {
                    RemoveColumns();
                }
                else
                {
                    InsertDragModels();
                }
                DisableSlider();
                ResetItemSelection();
                UpdateRowsAndColumnInCurrentScreenLayout();
            }
        }

        private void ResetItemSelection()
        {
            var layoutList = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList;
            layoutList.ForEach(layout => layout.IsItemSelected = false);
        }

        private void UpdateColumnsToOneForMobile()
        {
            if (CurrentSelectedDeviceTypeEnum == ScreenLayoutDeviceTypeEnum.Mobile)
            {
                selectedColumns = 1;
                return;
            }
        }

        /// <summary>
        /// This list is bound with the UI for rendering the data in the 
        /// add widget listing in side sheet.
        /// 
        /// This data will be filled through the API when it arrives. This
        /// contains the icon, widget title and description for particalar 
        /// widget.
        /// </summary>
        private List<AddWidgetModel> _addWidgetModelsList = [];
        public List<AddWidgetModel> AddWidgetModelsList
        {
            get => _addWidgetModelsList;
            set
            {
                _addWidgetModelsList.Clear();
                _addWidgetModelsList.AddRange(value);
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This param contains the selected DeviceTypeScreenConfigList, which 
        /// user is about to Copy.
        /// 
        /// This field represents the value currently selected in the 
        /// dropdown.
        /// </summary>
        public LayoutCopyOption<DeviceTypeScreenLayoutConfiguration>? SelectedDeviceTypeScreenToCopy { get; set; }

        /// <summary>
        /// This param is used to handle the screen title.
        /// 
        /// i.e. 
        /// Add Screen Layout = if user comes with add new screen layout option.
        /// Edit Screen Layout = if user comes with edit option to edit the screen layout.
        /// </summary>
        public string? ScreenTitle { get; set; }

        /// <summary>
        /// This param is used to identify the type of the device is selected from the tab
        /// 
        /// Using this, it would be easy to identify the view whether it is web, mobile or 
        /// tablet is selected.
        /// 
        /// This enum contains 3 values.
        /// 
        /// Web = 0
        /// Mobile = 1
        /// Tablet = 2
        /// 
        /// </summary>
        private ScreenLayoutDeviceTypeEnum currentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Web;
        public ScreenLayoutDeviceTypeEnum CurrentSelectedDeviceTypeEnum
        {
            get
            {
                return currentSelectedDeviceTypeEnum;
            }
            set
            {
                currentSelectedDeviceTypeEnum = value;
            }
        }

        /// <summary>
        /// This param is used to save the old data.
        /// 
        /// Here old data is the one which came from previous screen by the means of edit.
        /// 
        /// This model is used to prefill the data in the field and compare the same at the time
        /// of saving the data.
        /// </summary>
        private DashboardLayoutDetail? DashboardLayoutDetailUnChangeModel { get; set; }

        /// <summary>
        /// This param is responsible for updating the changes performed by the user in the fields.
        /// 
        /// This model also contains the screen layout listing blocks which would further be utilized
        /// for merging and deleting.
        /// </summary>
        public DashboardLayoutDetail DashboardLayoutDetailModel { get; set; } = 
            new(new ScreenLayoutModel<ScreenLayoutListModel>()) { LayoutData = new() };

        [Parameter, SupplyParameterFromQuery(Name = "id")]
        public string DashboardLayoutId { get; set; } = string.Empty;

        private bool IsMergeButtonDisabled = true;

        private bool IsUnMergeButtonDisabled = true;

        /// <summary>
        /// This method used for initialize data.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            try
            {
                if (MainLayout != null)
                {
                    MainLayout.AppBarTitle = Strings.AddDashboardLayout;
                }

                await GetColors(); //This will fill the AvailableColors list with the colors.

                if (string.IsNullOrEmpty(DashboardLayoutId))
                {
                    ScreenTitle = Strings.AddDashboardLayout;
                    SetDummyDataForWidgetsSection();
                }
                else
                {
                    ScreenTitle = Strings.EditDashboardLayout;

                    var responseWrapper = await TerminalData.DataApi.ScreenLayoutGet<ScreenLayoutListModel>(
                        new ScreenLayoutIdRequest { ScreenLayoutId = DashboardLayoutId });

                    if (responseWrapper is { IsSuccess: true, Data: not null })
                    {
                        DashboardLayoutDetailModel = new DashboardLayoutDetail(responseWrapper.Data);

                        var layoutConfigBasedOnCurrentTab = GetConfigBasedOnCurrentTab();
                        selectedRows = layoutConfigBasedOnCurrentTab.Rows;
                        selectedColumns = layoutConfigBasedOnCurrentTab.Columns;
                       // await UpdateDimensions(); //Here we will update all the layouts for the tablet and large.
                        //await RefreshDropContainer();
                        await InvokeAsync(StateHasChanged);
                        DashboardLayoutDetailUnChangeModel = DashboardLayoutDetailModel.CloneDeep();
                        _ = FetchButtonLayoutDetails();
                    }
                }

                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                string message = ex.Message;
            }

            AddWidgetModelsList = MockWidgetDataProvider.GetDummyDataForAddWidgetSideSheet(AvailableColors,Utilities.GetFontSize());
            await FetchCopyLayoutOptions();

            Console.WriteLine($"OnAuthenticatedInitializedAsync: _pendingBreakpoint : {_pendingBreakpoint}");

            _isAuthInitialized = true;
            // This is used to call the SetHeightAndWidthForCell method only after the authentication is initialized
            // As SetHeightAndWidthForCell method was calling prior to the authentication results in the Row and Column set to 0
            if (_pendingBreakpoint != null)
            {
                SetHeightAndWidthForCell(_pendingBreakpoint.Value);
                _pendingBreakpoint = null;
            }
        }

        /// <summary>
        /// This is for updating the height and width of the cells based on the available resolution of the device/window.
        /// </summary>
        /// <param name="layoutConfigBasedOnCurrentTab"></param>
        private async Task UpdateDimensions(DeviceTypeScreenLayoutConfiguration? layoutConfigBasedOnCurrentTab = null,
            double totalViewPortHeight = 0,
            double totalViewPortWidth = 0,
            double currentViewPortWidth = 0,
            double currentViewPortHeight = 0)
        {
            try
            {
                await Task.Run(async () => {

                    if (layoutConfigBasedOnCurrentTab != null)
                    {
                        UpdateWidthHeight(layoutConfigBasedOnCurrentTab);
                    }
                    else
                    {
                        DashboardLayoutDetailModel?.LayoutData?.DeviceTypeScreenConfigList.ForEach(
                             (deviceTypeScreenConfig) =>
                             {
                                 UpdateWidthHeight(deviceTypeScreenConfig);
                             });
                    }

                });
            }
            catch (Exception ex) 
            { 
                Console.WriteLine("Exception in UpdateDimensions"+ex.StackTrace);
            }
        }

        private Tuple<double,double> GetTotalViewPortWidth(DeviceTypeScreenLayoutConfiguration layoutConfigBasedOnCurrentTab)
        {
            double totalWidth = 0;
            double totalHeight = CalculateTotalHeight(layoutConfigBasedOnCurrentTab);
            
            layoutConfigBasedOnCurrentTab.DragModels.FirstOrDefault()?.Columns.ForEach((column) =>
                {
                    totalWidth += column.Width;
                });
            return Tuple.Create(totalWidth, totalHeight);
        }

        private double CalculateTotalHeight(DeviceTypeScreenLayoutConfiguration layoutConfiguration,int index=0)
        {
                double height = 0.0;
                layoutConfiguration.DragModels.ForEach((dragModel) => {
                   var cell = dragModel.Columns.FirstOrDefault(((column)=>column.column == index));
                    if (cell != null) {
                        height += cell.Height;
                    }
                });
            return height;
        }

        /// <summary>
        /// This is for updating the height and width of the cells based on the available resolution of the device/window.
        /// </summary>
        /// <param name="layoutConfigBasedOnCurrentTab"></param>
        /// <returns>Task</returns>
        private  void UpdateWidthHeight(DeviceTypeScreenLayoutConfiguration layoutConfigBasedOnCurrentTab)
        {
                    if(layoutConfigBasedOnCurrentTab == null)
                     {
                        return;
                     }

                   // FillEmptyRows(layoutConfigBasedOnCurrentTab.DragModels,layoutConfigBasedOnCurrentTab);
                    var viewPort = GetTotalViewPortWidth(layoutConfigBasedOnCurrentTab);
                    Console.WriteLine("TotalWidth" + viewPort.Item1);
                    Console.WriteLine("TotalHeight" + viewPort.Item2); 
                    // Total viewport dimensions based on the existing layout
                    double totalViewPortHeight = viewPort.Item2;
                    double totalViewPortWidth = viewPort.Item1;
             
                    double currentViewPortWidth = AddWidgetBlockHeightWidth * layoutConfigBasedOnCurrentTab.Columns;
                    double currentViewPortHeight = AddWidgetBlockHeightWidth * layoutConfigBasedOnCurrentTab.Rows;
             
             
                    double differenceHeight = totalViewPortHeight - currentViewPortHeight;
                    double differenceWidth = totalViewPortWidth - currentViewPortWidth;

                    bool isAddingSpace = false; 

                    if(differenceHeight <= 0)
                    {
                        isAddingSpace = true;
                        differenceHeight = currentViewPortHeight - totalViewPortHeight;
                    }

                    if(differenceWidth <= 0)
                    {
                        isAddingSpace = true;
                        differenceWidth = currentViewPortWidth - totalViewPortWidth;
                    }


                   Console.WriteLine("DifferenceHeight" + differenceHeight);    
                   Console.WriteLine("DifferenceWidth" + differenceWidth); 
                   Console.WriteLine("IsMobile" + IsMobile(layoutConfigBasedOnCurrentTab));

            if ((differenceHeight > 0 || differenceWidth > 0) || IsMobile(layoutConfigBasedOnCurrentTab))
            {
                //TODO Need to investigate the issue of the breakpoint change it is not working as expected.
                AdjustCellDimensions(layoutConfigBasedOnCurrentTab.DragModels,
                                     totalViewPortWidth, totalViewPortHeight, differenceWidth, differenceHeight, isAddingSpace: isAddingSpace);
                layoutConfigBasedOnCurrentTab.TotalViewPortHeight = int.Parse(Math.Round(currentViewPortHeight).ToString());
                layoutConfigBasedOnCurrentTab.TotalViewPortWidth = int.Parse(Math.Round(currentViewPortWidth).ToString());
            }
            else {
                Console.WriteLine("Device Type not gone for the AdjustCellDimensions" + layoutConfigBasedOnCurrentTab.DeviceType+"");
            }
        }

        private bool IsMobile(DeviceTypeScreenLayoutConfiguration layoutConfiguration)
        {
            return layoutConfiguration.DeviceType == (int)ScreenLayoutDeviceTypeEnum.Mobile;
        }

        private void AdjustCellDimensions(List<DragModel> dragModels, double totalViewPortWidth, double totalViewPortHeight, double differenceWidth, double differenceHeight, bool isAddingSpace)
        {
            if (dragModels == null || dragModels.Count == 0) return;

            dragModels.ForEach(dragModel =>
            {
                Console.WriteLine("X:===>" + dragModel.Row);
                dragModel.Columns.ForEach(cell =>
                {
                    Console.WriteLine("Y:===>" + cell.column);
                    Console.WriteLine("WidthBefore:===>" + cell.Width);
                    // Adjust width
                    double proportionWidth = cell.Width / totalViewPortWidth;

                    double widthAdjustment = proportionWidth * differenceWidth;
                    cell.Width = isAddingSpace ? cell.Width + widthAdjustment : cell.Width - widthAdjustment;

                    if (!double.IsInfinity(cell.Width) && cell.Width > 0)
                    {
                        // Console.WriteLine($"Updated Width: {cell.Width}");
                        Console.WriteLine("WidthAfter:===>" + cell.Width);
                    }

                    Console.WriteLine("HeightBefore:===>" + cell.Height);
                    // Adjust height
                    double proportionHeight = cell.Height / totalViewPortHeight;
                    double heightAdjustment = proportionHeight * differenceHeight;
                    cell.Height = isAddingSpace ? cell.Height + heightAdjustment : cell.Height - heightAdjustment;

                    if (!double.IsInfinity(cell.Height) && cell.Height > 0)
                    {
                        Console.WriteLine("HeightAfter:===>" + cell.Height);
                    }
                });
            });
        }


        
        private async Task FetchCopyLayoutOptions()
        {
            var responseWrapper =
                await TerminalData.DataApi.ScreenLayoutSearchDetail<ScreenLayoutListModel>(new());
            var dashboardLayoutInfoModel = responseWrapper.Data ?? new();
            var dashboardLayoutConfigs = dashboardLayoutInfoModel.Select(infoModel => new DashboardLayoutDetail(infoModel));

            AvailableDashboardLayoutsToCopyFrom.Clear();
            foreach (var dashboardLayoutConfig in dashboardLayoutConfigs)
            {
                var layoutName = dashboardLayoutConfig.Name;
                var availableDeviceTypeScreenConfigs = dashboardLayoutConfig.LayoutData?.DeviceTypeScreenConfigList ?? new();

                foreach (var deviceTypeScreenConfig in availableDeviceTypeScreenConfigs)
                {
                    string screenSizeName = string.Empty;

                    switch (deviceTypeScreenConfig.DeviceType)
                    {
                        case (int)ScreenLayoutDeviceTypeEnum.Web:
                            screenSizeName = Strings.LargeSize;
                            break;
                        case (int)ScreenLayoutDeviceTypeEnum.Tablet:
                            screenSizeName = Strings.MediumSize;
                            break;
                        case (int)ScreenLayoutDeviceTypeEnum.Mobile:
                            screenSizeName = Strings.SmallSize;
                            break;
                    }

                    AvailableDashboardLayoutsToCopyFrom.Add(new()
                    {
                        LayoutConfig = deviceTypeScreenConfig,
                        Name = $"{layoutName} - {screenSizeName}",
                        LayoutId = dashboardLayoutConfig.ScreenLayoutId,
                    }
                    );
                }
            }

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is being called from the breakpoint observer.
        /// 
        /// As the breakpoint reduces, it also reduces the Add widget cell
        /// height and width.
        /// 
        /// For different breakpoint there is different add widget cell size.
        /// 
        /// sm = 105
        /// md = 120
        /// lg = 150
        /// xl = 180
        /// xxl = 200
        /// 
        /// Here Refreshing the drop container to render the updated size of
        /// the cells.
        /// </summary>
        /// <param name="value"></param>
        private async void SetHeightAndWidthForCell(Breakpoint value)
        {
            // This ensures breakpoint changes only occur after proper authentication initialization
            if (!_isAuthInitialized)
            {
                _pendingBreakpoint = value;
                return;
            }

            switch (value)
            {
                case Breakpoint.Sm:
                    AddWidgetBlockHeightWidth = 105;
                    WidthOfSideSheet = Strings.FiftyPercent;
                    break;
                case Breakpoint.Md:
                    AddWidgetBlockHeightWidth = 120;
                    WidthOfSideSheet = Strings.FourtyPercent;
                    break;
                case Breakpoint.Lg:
                    AddWidgetBlockHeightWidth = 150;
                    WidthOfSideSheet = Strings.ThirtyPercent;
                    break;
                case Breakpoint.Xl:
                    AddWidgetBlockHeightWidth = 180;
                    WidthOfSideSheet = Strings.TwentyFivePercent;
                    break;
                case Breakpoint.Xxl:
                    AddWidgetBlockHeightWidth = 200;
                    WidthOfSideSheet = Strings.TwentyPercent;
                    break;
            }

            var selectedScreenLayout = GetConfigBasedOnCurrentTab();
            if (IsFirstTime)
            {
                IsFirstTime = false;
              
                UpdateRowsAndColumn(selectedScreenLayout.Rows, selectedScreenLayout.Columns);
                LoadDummyDataInCopyFrom();
            } else
            {
                await RefreshDropContainer();
            }

            await UpdateDimensions();//Here we are updating the all the layouts of tablet and large.
            await RefreshDropContainer();
            await InvokeAsync(StateHasChanged);

            var dashboardModel = Utilities.Clone(DashboardLayoutDetailModel);
            DashboardLayoutDetailUnChangeModel = dashboardModel ?? new DashboardLayoutDetail(new ScreenLayoutModel<ScreenLayoutListModel> { LayoutData = new ScreenLayoutListModel()});
        }


        private async Task RefreshDropContainer()
        {
            await InvokeAsync(StateHasChanged);
            DropContainer.Refresh();
        }

        /// <summary>
        /// This will return the calculated view port value.
        /// </summary>
        /// <param name="calc">total row and column</param>
        /// <param name="addWidgetBlock">AddWidgetBlock</param>
        /// <returns></returns>

        private int GetTotalViewPort(int calc, int addWidgetBlock)
        {
            return calc * addWidgetBlock;
        }

        /// <summary>
        /// Below method is responsible for generating the dummy data for the 3 widgets which needs
        /// to be shown upon selection of the device type.
        /// 
        /// REMOVE THIS METHOD ONCE REAL DATA SET UP IS DONE.
        /// </summary>
        private void SetDummyDataForWidgetsSection()
        {
            CurrentSelectedDeviceTypeEnum = ScreenLayoutDeviceTypeEnum.Web;
            var layoutData = DashboardLayoutDetailModel.LayoutData;
            if (layoutData != null)
            {
                layoutData.DeviceTypeScreenConfigList =
                [
                    new DeviceTypeScreenLayoutConfiguration
                    {
                        Rows = 1,
                        Columns = 1,
                        DeviceType = (int)ScreenLayoutDeviceTypeEnum.Web,
                        TotalViewPortHeight = GetTotalViewPort(1, AddWidgetBlockHeightWidth),
                       TotalViewPortWidth = GetTotalViewPort(1, AddWidgetBlockHeightWidth),
                    },
                    new DeviceTypeScreenLayoutConfiguration()
                    {
                        Rows = 1,
                        Columns = 1,
                        DeviceType = (int)ScreenLayoutDeviceTypeEnum.Tablet,
                        TotalViewPortHeight = GetTotalViewPort(1, AddWidgetBlockHeightWidth),
                        TotalViewPortWidth = GetTotalViewPort(1, AddWidgetBlockHeightWidth),
                    },
                    new DeviceTypeScreenLayoutConfiguration()
                    {
                        Rows = 1,
                        Columns = 1,
                        DeviceType = (int)ScreenLayoutDeviceTypeEnum.Mobile,
                        TotalViewPortHeight = GetTotalViewPort(1, AddWidgetBlockHeightWidth),
                        TotalViewPortWidth = GetTotalViewPort(1, AddWidgetBlockHeightWidth),
                    },
                ];

                foreach (var item in layoutData.DeviceTypeScreenConfigList)
                {
                    for (var i = 0; i < 6; i++)
                    {
                        for (var j = 0; j < 6; j++)
                        {
                            item.DeviceTabScreenLayoutList.Add(
                                new ScreenLayoutDetailsModel
                                {
                                    ScreenDetailId = int.Parse($"{i}{j}"),
                                    IsItemSelected = false,
                                    Identifier = $"{i}{j}"
                                }
                            );
                        }
                    }
                }
            }
        }

        /// <summary>
        /// This method will be called once redering is done.
        /// 
        /// For the first render going to refresh the DropContainer to make
        /// Dropzone show the latest data present and bound in the list.
        /// </summary>
        /// <param name="firstRender"></param>
        /// <returns></returns>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                DropContainer.Refresh();
                await JSRuntime.InvokeVoidAsync("addTouchEventListener", divSection, DotNetObjectReference.Create(this));
                await BlazorJS.BlazorJSExtensions.ImportModuleBlazorJS(JSRuntime);
            }
        }

        [JSInvokable]
        public async Task ItemIsBeingDragged()
        {
            IsDragging = true;
        }

        long startDragTime = 0;
        long endDragTime = 0;
        [JSInvokable]
        public async Task ItemDragStarted()
        {
            DateTime now = DateTime.UtcNow;
            TimeSpan timeSpan = now - new DateTime(1970, 1, 1);
            startDragTime = (long)timeSpan.TotalMilliseconds;
            Console.WriteLine("Start Drag Time ===> " + startDragTime);
        }

        [JSInvokable]
        public async Task ItemDragEnded()
        {
            DateTime now = DateTime.UtcNow;
            TimeSpan timeSpan = now - new DateTime(1970, 1, 1);
            endDragTime = (long)timeSpan.TotalMilliseconds;
            Console.WriteLine("end Drag Time ===> " + endDragTime);
            Console.WriteLine("IsDragging ===> " + IsDragging);
        }

        /// <summary>
        /// This method is called from the razor component.
        /// 
        /// This function is responsible for copy method call.
        /// </summary>
        private void OnClickOfCopyButton()
        {
            CopySelectedLayoutToCurrentScreen();
        }

        /// <summary>
        /// This method will be called when there is any string
        /// text inserted in the search field of the side sheet
        /// to search for widget.
        /// 
        /// This method will be process upon every text letter
        /// inserted immediatly.
        /// </summary>
        private void UpdateListWithSearchedKeyWords()
        {
            var widgetListing = MockWidgetDataProvider.GetDummyDataForAddWidgetSideSheet(AvailableColors, Utilities.GetFontSize());
            AddWidgetModelsList.Clear();
            foreach (var item in widgetListing)
            {
                var title = item.WidgetTitle.ToLower();
                var searchTxt = searchWidgetText.ToLower();
                if (title.Contains(searchTxt))
                {
                    AddWidgetModelsList.Add(item);
                }
            }
        }

        /// <summary>
        /// This will return the colors from the API.
        /// </summary>
        private async Task GetColors()
        {
            if (AvailableColors.IsEmpty())
            {
                var serverColors = await TerminalData.DataApi.ColorGet();
                AvailableColors?.AddRange(serverColors?.Data ?? []);
                AvailableColors?.Insert(0,new ColorModel() { Name="Deep Teal", Value= AppColors.SecondaryGreen });
            }
        }

        /// <summary>
        /// This method will be called when tapped on the close button
        /// of the add widget side sheet.
        /// 
        /// Resulting behaviour is it will close the side sheet.
        /// </summary>
        private void OnClickOfCloseAddWidget()
        {
            IsSideDrawerOpen = false;
        }

        /// <summary>
        /// This method will be called when tapped on the Add widget
        /// button of the Gride.
        /// 
        /// Resulting behaviour is it will open the side sheet.
        /// </summary>
        private void OnClickOfAddWidget(ScreenLayoutDetailsModel screenLayoutDetailsModel)
        {
            ScreenLayoutDetailsModel = screenLayoutDetailsModel;
            SearchWidgetText = string.Empty;
            IsSideDrawerOpen = true;
        }

        /// <summary>
        /// This method will be fired from click of Edit button present
        /// on the Grid of already configured Screen layout widget.
        /// 
        /// This Method assigns data to local param for global access and
        /// in identification of add or edit widget flow.
        /// 
        /// The dialog showing process is initiated from here as well. 
        /// however, due to screenLayoutDetailsModel assignment, it will 
        /// operate as edit flow.
        /// </summary>
        /// 
        /// <param name="screenLayoutDetailsModel">
        /// This param contains the data of widget on which user has clicked.
        /// </param>
        /// 
        /// <returns>
        /// This method is returning task due to async operations.
        /// </returns>
        private async Task OnClickOfEditWidget(ScreenLayoutDetailsModel screenLayoutDetailsModel)
        {
            ScreenLayoutDetailsModel = screenLayoutDetailsModel;
            OnClickOfWidgetListItem(screenLayoutDetailsModel.WidgetId);
        }

        /// <summary>
        /// This method will be called when tapped on the widget listing
        /// item.
        /// 
        /// This method will process by showing the dialog respective to
        /// the type of widget pressed.
        /// </summary>
        /// <param name="id">
        /// This parameter represents the id which seperates the widgets
        /// 
        /// This [id] is bound to the enum number each representing the 
        /// type of widget.
        /// </param>
        private async void OnClickOfWidgetListItem(int id)
        {
            switch (id)
            {
                case (int)ScreenLayoutAddWidgetEnum.Cart:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Header:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.ItemList:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.MediaUpload:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.PageNavigation:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Text:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Switch:
                    await GetColors(); // Ensure colors are fetched before showing the dialog.
                    await ShowWidgetConfigurationDialog(id);
                    break;
                case (int)ScreenLayoutAddWidgetEnum.Scanner:
                    await ShowWidgetConfigurationDialog(id);
                    break;
                default:
                    SetWidgetConfigurations(id);
                    DropContainer.Refresh();
                    break;
            }
        }

        /// <summary>
        /// This method will show the dialog of Cart item configuration.
        /// 
        /// This dialog will be shown with the default values in the case
        /// when Screen layout widget object in list i.e. CartObj is null.
        /// 
        /// If data is already configured, i.e. using dialog if data is set,
        /// the dialog will come with set data.
        /// 
        /// These data will also be rendered in the grid from where user has 
        /// initiated the add widget.
        /// 
        /// </summary>
        /// 
        /// <param name="id">
        /// This id is used to indicate the respective widget item is selected.
        /// 
        /// This will highlight the widget item in widget listing side sheet.
        /// </param>
        /// 
        /// <returns>
        /// This method is returning task due to async operations.
        /// </returns>
        private async Task ShowWidgetConfigurationDialog(int id)
        {
            var widgetModel = AddWidgetModelsList.FirstOrDefault(item => item.Id == id);
            widgetModel.IsItemSelected = true;
            //Now get the actual object from the list and then set or pass in the Layout SwitchModel.

            var parameters = new DialogParameters<AddWidgetDialog>()
              {
                { dialog => dialog.AddWidgetData, widgetModel },
                { dialog => dialog.ScreenLayoutDetailsModelInfo, ScreenLayoutDetailsModel },
            };

            var options = GetCustomScreenLayoutDialog();
            var dialog = await DialogService?.ShowAsync<AddWidgetDialog>(string.Empty, parameters, options);
            var result = await dialog.Result;
            if (result != null && result.Data != null && !result.Canceled)
            {
                ScreenLayoutDetailsModel = await dialog.GetReturnValueAsync<ScreenLayoutDetailsModel>() ?? new ScreenLayoutDetailsModel();
                SetWidgetConfigurations(id);
            }

            widgetModel.IsItemSelected = false;
            DropContainer.Refresh();
            await InvokeAsync(StateHasChanged);
        }

        private void SetWidgetConfigurations(int id)
        {
            var widgetModel = AddWidgetModelsList.FirstOrDefault(item => item.Id == id);
            IsSideDrawerOpen = false;
            var screenLayout = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.FirstOrDefault((item) => item.Identifier == ScreenLayoutDetailsModel.Identifier);
            screenLayout.WidgetId = widgetModel.Id;
            screenLayout.WidgetName = GetWidgetNameAndImageFromId(widgetModel.Id).Item1;
            screenLayout.WidgetImage = GetWidgetNameAndImageFromId(widgetModel.Id).Item2;
            SearchWidgetText = string.Empty;
        }

        /// <summary>
        /// Below method generates the Widget name based on the ID passed 
        /// into it.
        /// 
        /// This Name is being assigned in the list of screen layout details model.
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        private Tuple<string, string> GetWidgetNameAndImageFromId(int id)
        {
            switch (id)
            {
                case (int)ScreenLayoutAddWidgetEnum.Scanner: return Tuple.Create(Strings.Scanner, AppStrings.Scanner);
                case (int)ScreenLayoutAddWidgetEnum.Cart: return Tuple.Create(Strings.Cart, AppStrings.ShoppingCartIconPath);
                case (int)ScreenLayoutAddWidgetEnum.Drawers: return Tuple.Create(Strings.Drawers, AppStrings.DrawersIconPath);
                case (int)ScreenLayoutAddWidgetEnum.Header: return Tuple.Create(Strings.Header, AppStrings.HeaderIconPath);
                case (int)ScreenLayoutAddWidgetEnum.ItemList: return Tuple.Create(Strings.ItemList, AppStrings.ItemListIconPath);
                case (int)ScreenLayoutAddWidgetEnum.LastTransactions: return Tuple.Create(Strings.LastTransactions, AppStrings.LastTransactionIconPath);
                case (int)ScreenLayoutAddWidgetEnum.MediaUpload: return Tuple.Create(Strings.MediaUpload, AppStrings.MediaUploadIconPath);
                case (int)ScreenLayoutAddWidgetEnum.PageNavigation: return Tuple.Create(Strings.PageNavigation, AppStrings.PageNavigationIconPath);
                case (int)ScreenLayoutAddWidgetEnum.Reports: return Tuple.Create(Strings.Reports, AppStrings.ReportsIconPath);
                case (int)ScreenLayoutAddWidgetEnum.Switch: return Tuple.Create(Strings.ScreenLayoutSwitchButton, AppStrings.SwitchIconPath);
                case (int)ScreenLayoutAddWidgetEnum.Text: return Tuple.Create(Strings.Text, AppStrings.TextIconPath);
                default: return Tuple.Create(string.Empty, string.Empty);
            }
        }

        /// <summary>
        /// This method provides the Dialog options to the widget configuration
        /// dialog shown through the widget listing.
        /// </summary>
        /// <returns></returns>
        private DialogOptions GetCustomScreenLayoutDialog()
        {
            return new DialogOptions()
            {
                BackdropClick = false,
                CloseButton = false,
                NoHeader = true,
                MaxWidth = MaxWidth.Small,
                CloseOnEscapeKey = false,
                Position = DialogPosition.Center,
            };
        }

        /// <summary>
        /// This method is responsible for Copying the entire data from list of available
        /// layout.
        /// 
        /// Upon copy, selected copy layout will be placed in Current ScreenLayoutConfigModel.
        /// 
        /// Rows, Columns, Listing and CopiedScreenLayoutFromId will be updated.
        /// 
        /// CopiedScreenLayoutFromId This is important as it will indicate from which copy layout
        /// content got copied to current config model.
        /// </summary>
        private async void CopySelectedLayoutToCurrentScreen()
        {
            var currentDashboardLayoutConfig = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList
                .FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum);

            if (currentDashboardLayoutConfig != null && SelectedDeviceTypeScreenToCopy != null)
            {
                currentDashboardLayoutConfig.TotalViewPortHeight =SelectedDeviceTypeScreenToCopy.LayoutConfig?.TotalViewPortHeight ?? 0;
                currentDashboardLayoutConfig.TotalViewPortWidth =SelectedDeviceTypeScreenToCopy.LayoutConfig?.TotalViewPortWidth ?? 0;

                currentDashboardLayoutConfig.Rows = SelectedDeviceTypeScreenToCopy.LayoutConfig?.Rows ?? 3;
                currentDashboardLayoutConfig.Columns = SelectedDeviceTypeScreenToCopy.LayoutConfig?.Columns ?? 3;

                var serializedDragModels = JsonSerializer.Serialize(SelectedDeviceTypeScreenToCopy.LayoutConfig?.DragModels);
                var list = JsonSerializer.Deserialize<List<DragModel>>(serializedDragModels);

                if (list != null)
                {
                    currentDashboardLayoutConfig.DragModels = list;
                }
                else
                {
                    currentDashboardLayoutConfig.DragModels = new List<DragModel>();
                }
            
                currentDashboardLayoutConfig.DeviceTabScreenLayoutList.Clear();
                // FillSelectedScreenToCopyFromId(SelectedDeviceTypeScreenToCopy.LayoutConfig?.DeviceTypeScreenConfigId);

                var serializedDeviceLayoutList = JsonSerializer.Serialize(SelectedDeviceTypeScreenToCopy.LayoutConfig?.DeviceTabScreenLayoutList);
                currentDashboardLayoutConfig.DeviceTabScreenLayoutList = JsonSerializer.Deserialize<List<ScreenLayoutDetailsModel>>(serializedDeviceLayoutList) ?? new();

                if (CurrentSelectedDeviceTypeEnum == ScreenLayoutDeviceTypeEnum.Mobile)
                {

                    //This is for the mobile only.
                    currentDashboardLayoutConfig.DragModels.ForEach((Item) =>
                    {
                        var cell = Item.Columns.FirstOrDefault((Item) => Item.column == 0);
                        if (cell != null)
                        {
                            cell.ColSpan = "1";
                            cell.Width = AddWidgetBlockHeightWidth;
                        }
                        Item.Columns.RemoveAll((item) => item.column > 0);
                    });

                    var matchingCells = GetColumns(0, currentDashboardLayoutConfig.DragModels);
                    var MissingBlocks = new List<Tuple<int, int>>();

                    matchingCells.ForEach((cell) =>
                    {
                        var colSpan = int.Parse(cell.Item2.ColSpan); //3
                        var rowSpan = int.Parse(cell.Item2.RowSpan); //3
                        var totalBlocks = colSpan * rowSpan;

                        if (totalBlocks > 1)
                        {
                            //This is merged cell.
                            var x = cell.Item1; //3
                            var y = cell.Item2.column; //0

                            for (int row = x; row < x + rowSpan; row++)
                            {
                                for (int col = y; col < y + colSpan; col++)
                                {
                                    var itemExist = currentDashboardLayoutConfig.DragModels[row].Columns.Find((cell) => cell.column == col);
                                    if (itemExist == null)
                                    {
                                        //30,
                                        MissingBlocks.Add(Tuple.Create(row, col));
                                    }
                                    else
                                    {
                                        itemExist.ColSpan = "1";
                                        itemExist.RowSpan = "1";
                                        itemExist.Height = AddWidgetBlockHeightWidth;
                                        itemExist.Width = AddWidgetBlockHeightWidth;
                                    }
                                }
                            }
                        }
                    });


                    MissingBlocks.ForEach((block) =>
                    {
                        try
                        {
                            Console.WriteLine($"Item Added{block.Item1}{block.Item2}");
                            currentDashboardLayoutConfig.DragModels[block.Item1].Columns.Insert(block.Item2, new()
                            {
                                column = block.Item2,
                                RowSpan = "1",
                                ColSpan = "1",
                                Height = AddWidgetBlockHeightWidth,
                                Width = AddWidgetBlockHeightWidth

                            });
                        }
                        catch (Exception e)
                        {
                            currentDashboardLayoutConfig.DragModels[block.Item1].Columns.Add(new()
                            {
                                column = block.Item2,
                                RowSpan = "1",
                                ColSpan = "1",
                                Height = AddWidgetBlockHeightWidth,
                                Width = AddWidgetBlockHeightWidth
                            });
                        }
                        var identifier = $"{block.Item1}{block.Item2}";

                        var screenModel = currentDashboardLayoutConfig.DeviceTabScreenLayoutList.FirstOrDefault((item) => item.Identifier.Equals(identifier));
                        if (screenModel == null)
                        {
                            currentDashboardLayoutConfig.DeviceTabScreenLayoutList.Add(new()
                            {
                                Identifier = identifier
                            });
                        }
                    });
                }

                UpdateRowsAndColumn(currentDashboardLayoutConfig.Rows, currentDashboardLayoutConfig.Columns);
                UpdateRowsAndColumnInCurrentScreenLayout();
                ResetSelectedScreenToCopyInstance();
                var layoutConfig = GetConfigBasedOnCurrentTab();
                var screenLayoutList = layoutConfig.DeviceTabScreenLayoutList;
                screenLayoutList.ForEach(item => item.IsItemSelected = false);
                await UpdateDimensions(layoutConfig);
                await RefreshDropContainer();
            }
        }

        /// <summary>
        /// This method is responsible to update the Layout bound params 
        /// of the Rows and Columns.
        /// 
        /// Here SelectedRows and SelectedeColumns are string as it shows 
        /// the current selected values in the dropdown.
        /// </summary>
        /// <param name="rows">
        /// rows = This is int value containing the amount of rows need to
        /// set. 
        /// 
        /// This will also result in updating the DropZone Grid to 
        /// selected Grid.
        /// </param>
        /// <param name="columns">
        /// columns = This is int value containing the amount of columns need to
        /// set. 
        /// 
        /// This will also result in updating the DropZone Grid to 
        /// selected Grid. 
        /// 
        ///</param>
        private void UpdateRowsAndColumn(int rows, int columns)
        {
            selectedRows = rows;
            selectedColumns = columns;
            UpdateColumnsToOneForMobile();
            UpdateRowsAndColumnInCurrentScreenLayout();
            InsertDragModels();
        }

        /// <summary>
        /// This method will update the Rows and Columns values in the current
        /// selected config model with the rows and columns selected in the 
        /// dropdown.
        /// 
        /// </summary>
        private async void UpdateRowsAndColumnInCurrentScreenLayout()
        {
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum);
            if (screenLayout != null)
            {
                screenLayout.Rows = int.Parse(SelectedRows);
                screenLayout.Columns = int.Parse(SelectedColumns);
                //  UpdateDragModels(screenLayout);
                await UpdateMergedButtonState();
            }

            await InvokeAsync(StateHasChanged);
            if (DropContainer != null)
                DropContainer.Refresh();
        }

        private void RemoveColumns()
        {
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum);
            if (screenLayout != null)
            {
                screenLayout.Rows = int.Parse(SelectedRows);
                screenLayout.Columns = int.Parse(SelectedColumns);
            }

            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            var list = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList;

            //Needs to maintain this with the column also
            var ExtraColumns = new List<Tuple<Position, int>>(); //here first item is pos and
                                                                 //second item is missingBlockCount
            var MissingBlocks = new List<Tuple<int, int>>();

            //This is for the columns removal.

            Console.WriteLine("Extra columns removed");

            dragModels.ForEach((Item) =>
            {
                var matchingCells = Item.Columns;
                var extraSpansToRemove = oldSelectedColumn - screenLayout.Columns;

                MissingBlocks.Clear();

                for (int index = matchingCells.Count - 1; index >= 0; index--)
                {
                    if (extraSpansToRemove > 0)
                    {
                        var cell = matchingCells[index];
                        var colSpan = int.Parse(cell.ColSpan);
                        var rowSpan = int.Parse(cell.RowSpan);
                        var totalBlocks = colSpan * rowSpan;

                        if (totalBlocks > 1)
                        {
                            //This is merged cell.
                            var x = int.Parse(Item.Row); //3
                            var y = cell.column; //0

                            for (int row = x; row < x + rowSpan; row++)
                            {
                                for (int col = y; col < y + colSpan; col++)
                                {
                                    var itemExist = dragModels[row].Columns.Find((cell) => cell.column == col);
                                    if (itemExist == null)
                                    {
                                        //30,
                                        MissingBlocks.Add(Tuple.Create(row, col));
                                    }
                                    else
                                    {
                                        itemExist.ColSpan = "1";
                                        itemExist.RowSpan = "1";
                                        itemExist.Height = AddWidgetBlockHeightWidth;
                                        itemExist.Width = AddWidgetBlockHeightWidth;
                                    }
                                }
                            }
                        }

                    }
                    extraSpansToRemove--;
                }

                MissingBlocks.ForEach((block) =>
                {
                    Console.WriteLine($"MissingItemAdded==========>{block.Item1},{block.Item2}");
                    try
                    {
                        dragModels[block.Item1].Columns.Insert(block.Item2, new()
                        {
                            column = block.Item2,
                            RowSpan = "1",
                            ColSpan = "1",
                            Height = AddWidgetBlockHeightWidth,
                            Width = AddWidgetBlockHeightWidth
                        });
                    }
                    catch (Exception e)
                    {
                        dragModels[block.Item1].Columns.Add(new()
                        {
                            column = block.Item2,
                            RowSpan = "1",
                            ColSpan = "1",
                            Height = AddWidgetBlockHeightWidth,
                            Width = AddWidgetBlockHeightWidth
                        });
                    }
                    var identifier = $"{block.Item1}{block.Item2}";
                    var screenModel = list.FirstOrDefault((item) => item.Identifier.Equals(identifier));
                    if (screenModel == null)
                    {
                        list.Add(new()
                        {
                            Identifier = identifier
                        });
                    }
                });
            });

            //Remove the extra columns now.

            ExtraColumns.Clear();

            dragModels.ForEach((Item) =>
            {
                var extraSpansToRemove = oldSelectedColumn - screenLayout.Columns;
                var x = int.Parse(Item.Row);
                for (int index = Item.Columns.Count - 1; index >= 0; index--)
                {
                    if (extraSpansToRemove > 0)
                    {
                        ExtraColumns.Add(Tuple.Create(new Position(x, Item.Columns[index].column), extraSpansToRemove));
                        extraSpansToRemove--;
                    }
                }
            });
            //Removal cell block

            ExtraColumns.ForEach((item) =>
                RemoveCell(dragModels, item.Item1.x, item.Item1.y));
        }

        private void RemoveRows()
        {
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum);
            if (screenLayout != null)
            {
                screenLayout.Rows = int.Parse(SelectedRows);
                screenLayout.Columns = int.Parse(SelectedColumns);
            }

            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            var list = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList;

            //Needs to maintain this with the column also
            var ExtraColumns = new List<Tuple<Position, int>>(); //here first item is pos and

            var MissingBlocks = new List<Tuple<int, int>>(); //second item is missingBlockCount

            //This is just for the finding the missing block and add in the dragModels
            for (int col = 0; col < screenLayout.Columns; col++)
            {
                var extraSpansToRemove = oldSelectedRow - screenLayout.Rows;

                var matchingCells = GetColumns(col, dragModels); //This is the matching cell of for each columns

                matchingCells.Reverse();

                MissingBlocks.Clear();

                matchingCells.ForEach((cell) =>
                {
                    if (extraSpansToRemove > 0) //Stop loop here when extraSpansToRemove is 0.
                    {
                        var colSpan = int.Parse(cell.Item2.ColSpan); //3
                        var rowSpan = int.Parse(cell.Item2.RowSpan); //3
                        var totalBlocks = colSpan * rowSpan;

                        if (totalBlocks > 1)
                        {
                            //This is merged cell.
                            var x = cell.Item1; //3
                            var y = cell.Item2.column; //0

                            for (int row = x; row < x + rowSpan; row++)
                            {
                                for (int col = y; col < y + colSpan; col++)
                                {
                                    var itemExist = dragModels[row].Columns.Find((cell) => cell.column == col);
                                    if (itemExist == null)
                                    {
                                        MissingBlocks.Add(Tuple.Create(row, col));
                                    }
                                    else
                                    {
                                        itemExist.ColSpan = "1";
                                        itemExist.RowSpan = "1";
                                        itemExist.Height = AddWidgetBlockHeightWidth;
                                        itemExist.Width = AddWidgetBlockHeightWidth;
                                    }
                                }
                            }
                        }
                    }
                    extraSpansToRemove--;
                });

                //This loop is for removal and nested below is for adding the new blocks
                MissingBlocks.ForEach((block) =>
                {
                    Console.WriteLine($"MissingItemAdded==========>{block.Item1},{block.Item2}");
                    try
                    {
                        dragModels[block.Item1].Columns.Insert(block.Item2, new()
                        {
                            column = block.Item2,
                            RowSpan = "1",
                            ColSpan = "1",
                            Height = AddWidgetBlockHeightWidth,
                            Width = AddWidgetBlockHeightWidth
                        });
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine(e.StackTrace);
                        dragModels[block.Item1].Columns.Add(new()
                        {
                            column = block.Item2,
                            RowSpan = "1",
                            ColSpan = "1",
                            Height = AddWidgetBlockHeightWidth,
                            Width = AddWidgetBlockHeightWidth
                        });
                    }
                    var identifier = $"{block.Item1}{block.Item2}";
                    var screenModel = list.FirstOrDefault((item) => item.Identifier.Equals(identifier));
                    if (screenModel == null)
                    {
                        list.Add(new()
                        {
                            Identifier = identifier
                        });
                    }
                });
            }

            //Here we are adding the items inside the Extra Columns for the removal purpose.

            ExtraColumns.Clear();

            for (int col = 0; col < screenLayout.Columns; col++)
            {
                // Console.WriteLine("Columns" + col);
                var extraSpansToRemove = oldSelectedRow - screenLayout.Rows;
                //  Console.WriteLine("extraSpansToRemove" + extraSpansToRemove);

                var matchingCells = GetColumns(col, dragModels); //This is the matching cell of for each columns

                //  Console.WriteLine("totalRowSpan" + totalRowSpan);

                //   matchingCells.ForEach((item) => Console.WriteLine("Item"+item.Item1+item.Item2.ToString()));
                //   Console.WriteLine("TotalRowSpan"+totalRowSpan+"   "+"Extra Spans To Remove"+ extraRowsToRemove);

                matchingCells.Reverse();

                matchingCells.ForEach((cell) =>
                {
                    if (extraSpansToRemove > 0)
                    {
                        ExtraColumns.Add(Tuple.Create(new Position(cell.Item1, cell.Item2.column), extraSpansToRemove));
                        extraSpansToRemove--;
                    }
                });
            }

            //Removal cell block

            ExtraColumns.ForEach((item) =>
                RemoveCell(dragModels, item.Item1.x, item.Item1.y));

            Console.WriteLine("TotalRow===>" + dragModels.Count);

        }

        private void InsertDragModels()
        {
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum);
            if (screenLayout != null)
            {
                screenLayout.Rows = int.Parse(SelectedRows);
                screenLayout.Columns = int.Parse(SelectedColumns);
            }

            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            var list = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList;

            var occupiedPositions = new HashSet<(int x, int y)>();
            // Initialize occupied positions based on current
            for (int i = 0; i < dragModels.Count; i++)
            {
                for (int j = 0; j < dragModels[i].Columns.Count; j++)
                {

                    int rowSpan = int.Parse(dragModels[i].Columns[j].RowSpan);

                    int colSpan = int.Parse(dragModels[i].Columns[j].ColSpan);

                    var totalBlocks = colSpan * rowSpan;

                    if (totalBlocks > 1)
                    {
                        //This is merged cell.
                        var x = int.Parse(dragModels[i].Row); //3
                        var y = dragModels[i].Columns[j].column; //0

                        for (int row = x; row < x + rowSpan; row++)
                        {
                            for (int col = y; col < y + colSpan; col++)
                            {
                                occupiedPositions.Add((row, col));
                            }
                        }
                    }
                    else
                    {
                        for (int x = i; x < i + rowSpan; x++)
                        {
                            for (int y = j; y < j + colSpan; y++)
                            {
                                occupiedPositions.Add((x, y));
                            }
                        }
                    }

                }
            }

            //here we will add the missing blocks.
            if (screenLayout != null)
            {
                for (int i = 0; i < screenLayout.Rows; i++)
                {
                    var dragModel = dragModels.Count > i ? dragModels[i] : new DragModel();
                    var row = i.ToString();
                    dragModel.Row = row;
                    for (int j = 0; j < screenLayout.Columns; j++)
                    {
                        var col = j.ToString();

                        Column? column = dragModel.Columns.Find((item) => item.column == j);

                        if (column == null && !occupiedPositions.Contains((i, j)))  // &&) //SumOfColSpan(dragModel.columns) < screenLayout.Columns && SumOfRowSpan(j) < screenLayout.Rows && 
                        {
                            Console.WriteLine($"New Cell Added({i},{j})");
                            Console.WriteLine("AddWidgetHeight" + AddWidgetBlockHeightWidth);
                            try
                            {
                                dragModel.Columns.Insert(j, new() //Identify from here for position 1,3
                                {
                                    column = j,
                                    RowSpan = "1",
                                    ColSpan = "1",
                                    Height = AddWidgetBlockHeightWidth,
                                    Width = AddWidgetBlockHeightWidth
                                });
                            }
                            catch (Exception e)
                            {
                                dragModel.Columns.Add(new() //Identify from here for position 1,3
                                {
                                    column = j,
                                    RowSpan = "1",
                                    ColSpan = "1",
                                    Height = AddWidgetBlockHeightWidth,
                                    Width = AddWidgetBlockHeightWidth
                                });
                            }
                            var screenItem = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.Find((item) => item.Identifier == $"{i}{j}");

                            if (screenItem == null)
                            {
                                GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.Add(new()
                                {
                                    Identifier = $"{i}{j}"
                                });
                            }
                        }
                    }

                    if (dragModels.Count > i == false)
                        GetConfigBaseDragModelOnCurrentTab().Insert(i, dragModel);
                }
            }

        }

        public void UpdateDragModels(DeviceTypeScreenLayoutConfiguration screenLayout)
        {
            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            var list = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList;

            //This is for the rows removal only.

            //All is working fine, but except need to handle extra rows and columns are added so
            // Need to check the extra cells are being added so we need to avoid to adding.
            //So please make sure those positions are already added into the occupied position.
            // Track occupied positions
            var occupiedPositions = new HashSet<(int x, int y)>();
            // Initialize occupied positions based on current
            for (int i = 0; i < dragModels.Count; i++)
            {
                for (int j = 0; j < dragModels[i].Columns.Count; j++)
                {

                    int rowSpan = int.Parse(dragModels[i].Columns[j].RowSpan);

                    int colSpan = int.Parse(dragModels[i].Columns[j].ColSpan);

                    for (int x = i; x < i + rowSpan; x++)
                    {
                        for (int y = j; y < j + colSpan; y++)
                        {
                            occupiedPositions.Add((x, y));
                        }
                    }
                }
            }
            Console.WriteLine("Occupied positions");
            foreach ((int x, int y) in occupiedPositions)
            {
                Console.WriteLine($"{x}{y}");
            }

            //here we will add the missing blocks.

            for (int i = 0; i < screenLayout.Rows; i++)
            {
                var dragModel = dragModels.Count > i ? dragModels[i] : new DragModel();
                var row = i.ToString();
                dragModel.Row = row;
                for (int j = 0; j < screenLayout.Columns; j++)
                {
                    var col = j.ToString();
                    Column? column = dragModel.Columns.Find((item) => item.column == j);

                    if (column == null && SumOfColSpan(dragModel.Columns) < screenLayout.Columns && SumOfRowSpan(j) < screenLayout.Rows && !occupiedPositions.Contains((i, j)))  // &&)
                    {
                        Console.WriteLine($"New Cell Added({i},{j})");
                        try
                        {
                            dragModel.Columns.Insert(j, new() //Identify from here for position 1,3
                            {
                                column = j,
                                RowSpan = "1",
                                ColSpan = "1",
                                Width = AddWidgetBlockHeightWidth,
                                Height = AddWidgetBlockHeightWidth
                            });
                        }
                        catch (Exception e)
                        {
                            /*  dragModel.columns.Add(new() //Identify from here for position 1,3
                              {
                                  column = j,
                                  RowSpan = "1",
                                  ColSpan = "1",
                              });*/
                        }
                        var screenItem = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.Find((item) => item.Identifier == $"{i}{j}");

                        if (screenItem == null)
                        {
                            GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.Add(new()
                            {
                                Identifier = $"{i}{j}"
                            });
                        }
                    }
                }

                if (dragModels.Count > i == false)
                    GetConfigBaseDragModelOnCurrentTab().Insert(i, dragModel);
            }
        }

        private void InsertItem(DragModel dragModel, string row, int col, List<ScreenLayoutDetailsModel> list, bool occupiedPositions)
        {
            if (!occupiedPositions)
            {
                try
                {
                    if (dragModel.Columns.FirstOrDefault((item) => item.column == col) == null)
                        dragModel.Columns.Insert(col, new() //Identify from here for position 1,3
                        {
                            column = col,
                            RowSpan = "1",
                            ColSpan = "1",
                            Height = AddWidgetBlockHeightWidth,
                            Width = AddWidgetBlockHeightWidth
                        });
                    Console.WriteLine($"New Item Added{dragModel.Row}{col}");
                }
                catch (Exception e)
                {
                    return;
                }
                var screenItem = list.Find((item) => item.Identifier == $"{row}{col}");

                if (screenItem == null)
                {
                    list.Add(new()
                    {
                        Identifier = $"{row}{col}"
                    });
                }
            }
        }

        private bool RemoveCell(List<DragModel> dragModels, int index, int col)
        {
            try
            {
                var itemRemoved = dragModels[index].Columns.RemoveAll((item) => item.column == col);
                var item = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.Find((item) => item.Identifier.Equals($"{index}{col}"));
                if (item != null)
                    item.IsItemSelected = false;
                if (itemRemoved > 0)
                {
                    Console.WriteLine($"Removed item({index},{col})");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return false;
            }
            return true;
        }

        private List<Tuple<int, Column>> GetColumns(int col, List<DragModel> dragModels)
        {

            var columns = new List<Tuple<int, Column>>();

            for (int i = 0; i < dragModels.Count; i++)
            {
                var cell = dragModels[i].Columns.Find((item) => item.column == col);
                if (cell != null)
                {
                    columns.Add(Tuple.Create(i, cell));
                }
            }

            return columns;
        }

        private int SumOfColSpan(List<Column> columns)
        {
            int totalSum = 0;
            columns.ForEach((item) =>
            {
                var rowSpan = int.Parse(item.ColSpan);
                var colSpan = int.Parse(item.RowSpan);

                if (colSpan > 1)
                {
                    colSpan = colSpan * rowSpan;
                }

                totalSum += colSpan;
            });
            return totalSum;
        }

        private int SumOfRowSpan(List<Tuple<int, Column>> columns)
        {
            int totalSum = 0;
            columns.ForEach((item) =>
            {
                var cell = item.Item2;
                if (cell != null)
                {
                    totalSum += int.Parse(cell.RowSpan);
                }
            });
            return totalSum;
        }

        private int SumOfRowSpan(int y)
        {
            int totalSum = 0;
            GetConfigBaseDragModelOnCurrentTab().ForEach((item) =>
            {
                var cell = item.Columns.Find((item) => item.column == y);
                if (cell != null)
                {
                    var rowSpan = int.Parse(cell.RowSpan);
                    var colSpan = int.Parse(cell.ColSpan);
                    if (rowSpan > 1)
                    {
                        rowSpan = rowSpan * colSpan;
                    }
                    totalSum += rowSpan;
                }
            });
            return totalSum;
        }

        private int SumOfRowSpan(List<Column> columns)
        {
            int totalSum = 0;
            columns.ForEach((item) =>
            {
                var rowSpan = int.Parse(item.RowSpan);
                var colSpan = int.Parse(item.ColSpan);
                if (rowSpan > 1 || colSpan > 1)
                {
                    rowSpan = rowSpan * colSpan;
                }
                totalSum += rowSpan;
            });
            return totalSum;
        }

        /// <summary>
        /// This section loads the data in Copy layout from section and copies data to the screen layout.
        /// 
        /// REMOVE THIS METHOD AFTER API INTEGRATION. AS THIS DATA WILL COME FROM API.
        /// </summary>
        private void LoadDummyDataInCopyFrom()
        {
            CopyFromScreenLayout.DeviceTypeConfigList.Clear();
            CopyFromScreenLayout.DeviceTypeConfigList.Add
            (
                new DeviceTypeScreenLayoutConfiguration
                {
                    Rows = 4,
                    Columns = 6,
                    DeviceType = (int)ScreenLayoutDeviceTypeEnum.Web,
                }
            );
            CopyFromScreenLayout.DeviceTypeConfigList.Add
            (
                new DeviceTypeScreenLayoutConfiguration
                {
                    Rows = 5,
                    Columns = 1,
                    DeviceType = (int)ScreenLayoutDeviceTypeEnum.Mobile,
                }
            );
            CopyFromScreenLayout.DeviceTypeConfigList.Add
            (
                new DeviceTypeScreenLayoutConfiguration()
                {
                    Rows = 2,
                    Columns = 5,
                    DeviceType = (int)ScreenLayoutDeviceTypeEnum.Tablet,
                }
            );
            foreach (var item in CopyFromScreenLayout.DeviceTypeConfigList)
            {
                for (var i = 0; i < 6; i++)
                {
                    for (var j = 0; j < 6; j++)
                    {
                        if (item.DeviceTabScreenLayoutList == null)
                        {
                            item.DeviceTabScreenLayoutList = new();
                        }
                        item.DeviceTabScreenLayoutList.Add
                        (
                            new ScreenLayoutDetailsModel()
                            {
                                ScreenDetailId = int.Parse($"{i}{j}"),
                                IsItemSelected = false,
                                Identifier = $"{i}{j}"
                            }
                        );
                    }
                }
            }
            // UpdateCopyScreenLayoutList(DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum)?.DeviceType ?? string.Empty);
        }

        private bool IsShowEditButton(int widgetId)
        {
            switch (widgetId)
            {
                case (int)ScreenLayoutAddWidgetEnum.Drawers: return false;
                case (int)ScreenLayoutAddWidgetEnum.LastTransactions: return false;
                case (int)ScreenLayoutAddWidgetEnum.Reports: return false;
                case (int)ScreenLayoutAddWidgetEnum.Switch: return true;
                case (int)ScreenLayoutAddWidgetEnum.Scanner: return true;
                default: return true;
            }
        }

        /// <summary>
        /// This method is bound with the dropzone.
        /// 
        /// This method has logic to swap the position of two button grid layout. This method will
        /// only work when there is any item rendered in the button layout.
        /// </summary>
        /// <param name="dropItem"></param>
        private void ItemUpdated(MudItemDropInfo<ScreenLayoutDetailsModel> dropItem)
        {
            /*var screenLayout = GetConfigBasedOnCurrentTab();
            var isAnyItemSelected = screenLayout.DeviceTabScreenLayoutList.FirstOrDefault(item => item.IsItemSelected == true) != null;
            if (!isAnyItemSelected)
            {*/
            var item = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(x => x.DeviceType == (int)CurrentSelectedDeviceTypeEnum)?.DeviceTabScreenLayoutList.FirstOrDefault(x => x.Identifier == dropItem.DropzoneIdentifier);
            Console.WriteLine("===> CAME TO SWITCH THE LOCATIONS");
            Console.WriteLine("===> IsDragging (ItemUpdated) : " + IsDragging);
            if (item != null)
            {
                if (item != null)
                {
                    item.Identifier = dropItem.Item.Identifier.ToString();
                    dropItem.Item.Identifier = dropItem.DropzoneIdentifier;
                }
                // var index = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(x => x.DeviceType == (int)CurrentSelectedDeviceTypeEnum)?.DeviceTabScreenLayoutList.IndexOf(item);
                // var draggedScreenModel = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(x => x.DeviceType == (int)CurrentSelectedDeviceTypeEnum)?.DeviceTabScreenLayoutList[index ?? 0];
                // if (draggedScreenModel != null)
                // {
                //     draggedScreenModel.Identifier = dropItem.Item.Identifier.ToString();
                //     dropItem.Item.Identifier = dropItem.DropzoneIdentifier;
                // }
                Console.WriteLine("===> COMPLETED SWITCHING POSITIONS.");
                //Console.WriteLine("===> STATUS OF FLAG : " + IsDragging);
            }
            //IsDragging = false;
            Console.WriteLine("IsDragging (post item updated) ===> " + IsDragging);
            /*}*/
        }

        private bool GetWhetherItemCanBeDropped(ScreenLayoutDetailsModel screenLayoutModel, string identifier)
        {
            //if (!IsDragging) return false;
            Console.WriteLine("CAME IN CAN DROP FUNCTION...");
            if (screenLayoutModel.Identifier == identifier)
            {
                return true;
            }
            var destinationCell = GetCellFromIdentifier(identifier);
            var travellingCell = GetCellFromIdentifier(screenLayoutModel.Identifier);
            var CanDropItem = (endDragTime - startDragTime) < 250;
            Console.WriteLine("UPDATE ===> Will can drop return false ? : " + CanDropItem);
            if (destinationCell == null || travellingCell == null)
                return false;

            Console.WriteLine("UPDATE ===> identifier: " + identifier);
            Console.WriteLine("UPDATE ===> SCREEN LAYOUT IDENTIFIERS : " + screenLayoutModel.Identifier);

            IsDragging = false;
            IsItemCanBeDropped = destinationCell.RowSpan == travellingCell.RowSpan && destinationCell.ColSpan == travellingCell.ColSpan;
            return IsItemCanBeDropped;
        }

        private Column? GetCellFromIdentifier(string identifier)
        {
            var currentDragModels = GetConfigBasedOnCurrentTab().DragModels;
            var position = GetPosition(identifier);
            if (position != null)
            {
                var cell = currentDragModels[position.x].Columns.FirstOrDefault((item) => item.column == position.y);
                if (cell != null)
                {
                    return cell;
                }
            }
            return null;
        }

        /// <summary>
        /// This method use for save screen layout config details.
        /// 
        /// Here, at first we are validating the inputs that whether name and description
        /// whihc has entered in the fields are valid or not.
        /// 
        /// On Second part, we are checking for the valid widgets configurations in all 3
        /// types of the screen configurations.
        /// 
        /// </summary>
        private async void OnClickOfSaveButton()
        {
            if (await ValidateInputs() && ValidateWidgets())
            {
                await ObtainTotalHeightAndWidthOfPort();

                UpdateWidgetScreenLayout((int)ScreenLayoutDeviceTypeEnum.Web);
                UpdateWidgetScreenLayout((int)ScreenLayoutDeviceTypeEnum.Tablet);
                UpdateWidgetScreenLayout((int)ScreenLayoutDeviceTypeEnum.Mobile);

                string? errorMessage;       
                bool isSuccess = false;

                // If DashboardLayoutId is Empty, we are creating new record otherwise we're update an existing record
                if (string.IsNullOrEmpty(DashboardLayoutId))
                {
                    var responseWrapper = await TerminalData.DataApi
                        .ScreenLayoutCreate(new ScreenLayoutRequest<ScreenLayoutListModel>(DashboardLayoutDetailModel));

                    isSuccess = responseWrapper.IsSuccess;
                    errorMessage = responseWrapper.Error?.Message;
                }
                else
                {
                    var responseWrapper = await TerminalData.DataApi
                        .ScreenLayoutUpdate(new ScreenLayoutRequest<ScreenLayoutListModel>(DashboardLayoutDetailModel));

                    isSuccess = responseWrapper.IsSuccess;
                    errorMessage = responseWrapper.Error?.Message;
                }

                if (isSuccess)
                {
                    // Delete all the deleted images from that we have recorded from the ResetScreenLayoutWidgetConfigs method
                    foreach (var uploadedImageId in UploadedImageIdsToBeDeleted)
                    {
                        _ = await TerminalData.DataApi.ImageDelete(new() { ImageId = uploadedImageId });
                    }

                    NavigationManager?.NavigateTo(Routes.NavRoutes.ManageDashboardLayouts, false, true);
                }
                else
                {
                    if (string.IsNullOrEmpty(errorMessage) || Snackbar == null) return;

                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    Snackbar.Add(errorMessage, Severity.Error, config =>
                    {
                        config.Icon = Icons.Material.Outlined.Error;
                    });
                }
            }
        }

        private string GetDropContainerStyle()
        {
            //var height = AddWidgetBlockHeightWidth * GetConfigBasedOnCurrentTab().Columns;
            var width = (AddWidgetBlockHeightWidth * GetConfigBasedOnCurrentTab().Columns) + ((GetConfigBasedOnCurrentTab().Columns - 1) * 4);
            return $"justify-content:center; width: {width}px;";
        }

        /// <summary>
        /// This method is validating the list that whether list contains any widget
        /// of type cart or item list.
        /// 
        /// At first, The main list of all 3 screen size type is filtered with current rows
        /// and column of the screen which indicates the visible grid of the buttons.
        /// 
        /// This visible grid's list is sent to check widget for screen sizes.
        /// </summary>
        /// <returns>
        /// True : If all 3 screen size widget listing contains at least one cart and one item list.
        /// False: If all 3 screen size widget listing do not contains at least one cart and one item list.
        /// </returns>
        private bool ValidateWidgets()
        {
            MissingScreenWidgets = new List<string>();

            var deviceTypeConfigsList = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.CloneDeep();
            deviceTypeConfigsList.ForEach(config =>
            {
                if (config != null)
                {
                    var row = config.Rows;
                    var column = config.Columns;
                    config.DeviceTabScreenLayoutList = config.DeviceTabScreenLayoutList?.Where(config =>
                    {
                        var position = GetPosition(config.Identifier);
                        return (position?.x < row && position.y < column);
                    }).ToList();
                }
            });

            CheckWidgetsForScreenSize((int)ScreenLayoutDeviceTypeEnum.Web, deviceTypeConfigsList);
            CheckWidgetsForScreenSize((int)ScreenLayoutDeviceTypeEnum.Tablet, deviceTypeConfigsList);
            CheckWidgetsForScreenSize((int)ScreenLayoutDeviceTypeEnum.Mobile, deviceTypeConfigsList);

            if (MissingScreenWidgets.Count > 0)
            {
                if (Snackbar == null) return false;

                Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                Snackbar.Add(Utilities.BuildValidationMessage(MissingScreenWidgets), Severity.Warning, config =>
                {
                    config.Icon = Icons.Material.Outlined.Info;

                });
                return false;
            }
            return true;
        }

        private void UpdateWidgetScreenLayout(int deviceType)
        {
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(x => x.DeviceType == deviceType);
            if (screenLayout != null)
            {
                var row = screenLayout.Rows;
                var column = screenLayout.Columns;
                screenLayout.DeviceTabScreenLayoutList = screenLayout.DeviceTabScreenLayoutList.Where(config =>
                {
                    var position = GetPosition(config.Identifier);
                    return (position?.x < row && position.y < column);
                }).ToList();
            }
            //TODO insert empty td here.
           // DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(x => x.DeviceType == deviceType)?.DeviceTabScreenLayoutList.ForEach((item) => Console.WriteLine(item.Identifier));
        }

        private void CheckWidgetsForScreenSize(int deviceType, List<DeviceTypeScreenLayoutConfiguration> listToVerify)
        {
            var deviceTypeConfig = listToVerify.FirstOrDefault(x => x.DeviceType == deviceType)?.DeviceTabScreenLayoutList;

            if (deviceTypeConfig == null || Utilities.GetRequiredWidgets().Any(widget => !deviceTypeConfig.Any(y => y.WidgetName == widget)))
            {
                MissingScreenWidgets.Add(deviceType switch
                {
                    (int)ScreenLayoutDeviceTypeEnum.Mobile => Strings.SmallSize,
                    (int)ScreenLayoutDeviceTypeEnum.Tablet => Strings.MediumSize,
                    (int)ScreenLayoutDeviceTypeEnum.Web => Strings.LargeSize,
                    _ => ""
                });
            }
        }

        private Task ObtainTotalHeightAndWidthOfPort()
        {
            return Task.Run(() =>
            {
                DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.ForEach(item =>
                {
                   var viewPort =  GetTotalViewPortWidth(item);
                    item.TotalViewPortHeight = int.Parse(Math.Round(viewPort.Item2).ToString());
                    item.TotalViewPortWidth = int.Parse(Math.Round(viewPort.Item1).ToString());
                   // item.TotalViewPortWidth = item.Columns * AddWidgetBlockHeightWidth;
                  //  item.TotalViewPortHeight = item.Rows * AddWidgetBlockHeightWidth;

                    //TODO Apply the calculation based on the actual screen size.

                    item.DragModels.ForEach(model =>
                    {
                        var x = model.Row;
                        model.Columns.ForEach(cell =>
                        {
                            cell.CellLayoutDetails = item.DeviceTabScreenLayoutList.FirstOrDefault(data => data.Identifier.Equals($"{x}{cell.column}"));
                        });
                    });
                });
            });
        }

        /// <summary>
        /// This method used for show popup message.
        /// </summary>
        private void OnCancelClick()
        {
            NavigateBackToListingScreen();
        }

        /// <summary>
        /// This method will be called upon click of cancel or the back button press.
        /// 
        /// This function will check whether there are any changes performed or not. 
        /// If there are any changes, then it will show the unsaved changes dialog. other wise
        /// It will allow user to navigate back to the listing screen.
        /// </summary>
        private void NavigateBackToListingScreen()
        {
            try
            {
                var currentJson = JsonSerializer.Serialize(DashboardLayoutDetailModel);
                var unchangeJson = JsonSerializer.Serialize(DashboardLayoutDetailUnChangeModel);
                if (DashboardLayoutDetailModel.Equals(DashboardLayoutDetailUnChangeModel))
                {
                    NavigateTo(Routes.NavRoutes.ManageDashboardLayouts);
                }
                else
                {
                    ShowCancelDialog();
                }
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
        }

        /// <summary>
        /// This mentod used for show popup.
        /// </summary>
        private async void ShowCancelDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                 { dialog => dialog.VariantData, Variant.Text},
                 { dialog => dialog.IsShowNegativeButton, true},
                 { dialog => dialog.PositiveBtnTxt, AppStrings.KeepEditing },
                 { dialog => dialog.NegativeBtnTxt, AppStrings.DiscardChanges},
                 { dialog => dialog.DialogTitle, AppStrings.ChangesNotSavedTitle},
                 { dialog => dialog.ContentText, AppStrings.CancelScreenLayoutConfirmation },
            };
            var confirmationDialog = await DialogService?.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await confirmationDialog.Result;
            if (result != null && result.Canceled)
            {
                DashboardLayoutDetailModel.Name = DashboardLayoutDetailUnChangeModel?.Name ?? string.Empty;
                DashboardLayoutDetailModel.Description = DashboardLayoutDetailUnChangeModel?.Description ?? string.Empty;
                confirmationDialog.Close();
                NavigateTo(Routes.NavRoutes.ManageDashboardLayouts);
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        private List<DragModel> GetConfigBaseDragModelOnCurrentTab()
        {
            var screenLayout = GetConfigBasedOnCurrentTab();
            if (screenLayout != null)
            {
                return screenLayout.DragModels;
            }
            else
            {
                return new List<DragModel>();
            }
        }

        private DeviceTypeScreenLayoutConfiguration GetConfigBasedOnCurrentTab()
        {
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList
                .FirstOrDefault(item => item.DeviceType == (int)CurrentSelectedDeviceTypeEnum);
            if (screenLayout != null)
            {
                return screenLayout;
            }
            else
            {
                return new DeviceTypeScreenLayoutConfiguration();
            }
        }

        private List<Tuple<int, ScreenLayoutDetailsModel>>? GetSelectedItems()
        {
            List<Tuple<int, ScreenLayoutDetailsModel>> _list = new List<Tuple<int, ScreenLayoutDetailsModel>>();

            for (int i = 0; i < GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList.Count; i++)
            {
                if (GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList[i].IsItemSelected == true)
                {
                    _list.Add(Tuple.Create(i, GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList[i]));
                }
            }
            return _list;
        }

        public bool DetectShape(List<Tuple<int, ScreenLayoutDetailsModel>> cells)
        {
            if (IsRectangle(cells))
            {
                Console.WriteLine("Rectangle Detected", "true");
                return true;
            }
            else if (IsVerticalLine(cells))
            {
                Console.WriteLine("Vertical Detected", "true");
                return true;
            }
            else if (IsHorizontalLine(cells))
            {
                Console.WriteLine("Horizontal Detected", "true");
                return true;
            }
            else
            {
                Console.WriteLine("InValid Shape Detected", "true");
                return false;
            }
        }

        public bool IsHorizontalLine(List<Tuple<int, ScreenLayoutDetailsModel>> listItems)
        {
            var rows = listItems.Select((item) => GetPosition(item.Item2.Identifier)?.x).Distinct();

            //here we need to check actual x values. are same or not.

            List<int> x = new List<int>();
            var dragModels = GetConfigBaseDragModelOnCurrentTab();
            listItems.ForEach((item) =>
            {
                var position = GetPosition(item.Item2.Identifier);
                if (dragModels.Count > position.x)
                {
                    var cell = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                    if (cell != null)
                    {
                        var rowSpan = int.Parse(cell.RowSpan);
                        for (int i = 0; i < rowSpan; i++)
                        {
                            x.Add(position.x + i);
                        }
                    }
                }
            });
            // Check if all values in the list are the same
            bool allXValuesSame = x.Distinct().Count() == 1;
            if (!allXValuesSame)
            {
                return false;
            }

            var positions = new HashSet<int>();

            foreach (var item in listItems)
            {
                var pos = GetPosition(item.Item2.Identifier);

                if (pos != null)
                {
                    var Cell = dragModels[pos.x].Columns.Find((item) => item.column == pos.y);
                    if (Cell != null)
                    {
                        int colSpan = int.Parse(Cell.ColSpan ?? "1");
                        for (int y = pos.y; y < pos.y + colSpan; y++)
                        {
                            positions.Add(y);
                        }
                    }
                }
            }

            var sortedColumns = positions.OrderBy(y => y).ToList();

            for (int i = 1; i < sortedColumns.Count; i++)
            {
                if (sortedColumns[i] != sortedColumns[i - 1] + 1)
                {
                    return false;
                }
            }

            return rows.Count() == 1;
        }

        /// <summary>
        /// This method will set text in the grid block as add widget if 
        /// nothing is configured.
        /// 
        /// If Anything is configured, this method will set the respective 
        /// widget Name
        /// </summary>
        /// <param name="screenLayoutDetailsModel"></param>
        /// <returns></returns>
        public string GetAddWidgetText(ScreenLayoutDetailsModel screenLayoutDetailsModel)
        {
            return string.IsNullOrEmpty(screenLayoutDetailsModel.WidgetName) ? @Strings.AddWidgetText : (screenLayoutDetailsModel.WidgetName ?? string.Empty);
        }

        /// <summary>
        /// This method will set the image icon if any widget is configured.
        /// </summary>
        /// <param name="screenLayoutDetailsModel"></param>
        /// <returns></returns>
        public string GetAddWidgetIconText(ScreenLayoutDetailsModel screenLayoutDetailsModel)
        {
            return string.IsNullOrEmpty(screenLayoutDetailsModel.WidgetName) ? @Strings.PlusIcon : (screenLayoutDetailsModel.WidgetName ?? string.Empty);
        }

        public bool IsVerticalLine(List<Tuple<int, ScreenLayoutDetailsModel>> listItems)
        {
            var rows = listItems.Select((item) => GetPosition(item.Item2.Identifier)?.y).Distinct();
            //here we need to check actual x values. are same or not.
            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            List<int> Y = new List<int>();

            listItems.ForEach((item) =>
            {
                var position = GetPosition(item.Item2.Identifier);
                if (position != null)
                {
                    if (dragModels.Count > position.x)
                    {
                        var cell = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                        if (cell != null)
                        {
                            var rowSpan = int.Parse(cell.ColSpan);
                            for (int i = 0; i < rowSpan; i++)
                            {
                                Y.Add(position.y + i);
                            }
                        }
                    }
                }
            });
            // Check if all values in the list are the same
            bool allYValuesSame = Y.Distinct().Count() == 1;
            if (!allYValuesSame)
            {
                return false;
            }

            // Create a set to hold all covered positions
            var positions = new HashSet<int>();
            // Populate the positions set considering rowSpan
            foreach (var item in listItems)
            {
                var pos = GetPosition(item.Item2.Identifier);
                if (pos != null)
                {
                    var Cell = dragModels[pos.x].Columns.Find((item) => item.column == pos.y);
                    if (Cell != null)
                    {
                        int rowSpan = int.Parse(Cell.RowSpan);
                        for (int x = pos.x; x < pos.x + rowSpan; x++)
                        {
                            positions.Add(x);
                        }
                    }
                }
            }

            // Sort the row indices
            var xRowItems = positions.OrderBy(x => x).ToList();
            for (int i = 0; i < xRowItems.Count; i++)
            {
                if (i > 0)
                {
                    if (xRowItems[i] - xRowItems[i - 1] > 1 == true)
                    {
                        return false;
                    }
                }
            }
            return rows.Count() == 1;
        }

        public bool IsRectangle(List<Tuple<int, ScreenLayoutDetailsModel>> cells)
        {
            int? minX = cells.Min(cell => GetPosition(cell.Item2.Identifier)?.x);
            int? maxX = cells.Max(cell => GetPosition(cell.Item2.Identifier)?.x);
            int? minY = cells.Min(cell => GetPosition(cell.Item2.Identifier)?.y);
            int? maxY = cells.Max(cell => GetPosition(cell.Item2.Identifier)?.y);
            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            try
            {
                if (minX.HasValue && maxX.HasValue && minY.HasValue && maxY.HasValue)
                {

                    var positions = new HashSet<(int x, int y)>();
                    foreach (var cell in cells)
                    {
                        var pos = GetPosition(cell.Item2.Identifier);
                        if (pos != null)
                        {
                            if (dragModels.Count > pos.x)
                            {
                                var Cell = dragModels[pos.x].Columns.Find((item) => item.column == pos.y);
                                if (Cell != null)
                                {
                                    int rowSpan = int.Parse(Cell.RowSpan);
                                    int colSpan = int.Parse(Cell.ColSpan);
                                    for (int x = pos.x; x < pos.x + rowSpan; x++)
                                    {
                                        for (int y = pos.y; y < pos.y + colSpan; y++)
                                        {
                                            positions.Add((x, y));
                                        }
                                    }
                                }
                            }
                        }
                    }

                    var allX = positions.Select(p => p.x).Distinct();
                    var allY = positions.Select(p => p.y).Distinct();
                    minX = allX.Min();
                    maxX = allX.Max();
                    minY = allY.Min();
                    maxY = allY.Max();

                    for (int x = minX ?? 0; x <= maxX; x++)
                    {
                        for (int y = minY ?? 0; y <= maxY; y++)
                        {
                            if (!positions.Contains((x, y)))
                            {
                                return false;
                            }
                            /*if (cells.FindAll(item=>item.Item2.Identifier.Equals($"{x}{y}")).Count == 0) {
                                 return false; 
                            }*/
                        }
                    }

                    bool isSingleRow = (maxX - minX == 0);
                    bool isSingleColumn = (maxY - minY == 0);
                    return !(isSingleRow || isSingleColumn);
                }
                return false;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
                return false;
            }
        }

        private Tuple<int, ScreenLayoutDetailsModel>? GetTopLeftCell(List<Tuple<int, ScreenLayoutDetailsModel>> cells)
        {
            int? minX = cells.Min(cell => GetPosition(cell.Item2.Identifier)?.x);
            int? minY = cells.Min(cell => GetPosition(cell.Item2.Identifier)?.y);
            if (minX.HasValue && minY.HasValue)
            {
                return cells.Find((item) => item.Item2.Identifier.Equals($"{minX}{minY}"));//This is top left cell
            }
            return null;
        }

        private Tuple<int, int>? CalculateSpan(List<Tuple<int, ScreenLayoutDetailsModel>> cells)
        {
            int? minX = cells.Min(cell => GetPosition(cell.Item2.Identifier)?.x);
            int? maxX = cells.Max(cell => GetPosition(cell.Item2.Identifier)?.x);
            int? minY = cells.Min(cell => GetPosition(cell.Item2.Identifier)?.y);
            int? maxY = cells.Max(cell => GetPosition(cell.Item2.Identifier)?.y);
            var dragModels = GetConfigBaseDragModelOnCurrentTab();
            if (minX.HasValue && maxX.HasValue && minY.HasValue && maxY.HasValue)
            {
                // Initialize the maximum spans
                int rowSpan = 1; int colSpan = 1;
                // Traverse through the positions and check for the existing spans
                for (int x = minX.Value; x <= maxX.Value; x++)
                {
                    for (int y = minY.Value; y <= maxY.Value; y++)
                    {
                        var cell = cells.FirstOrDefault(c => GetPosition(c.Item2.Identifier)?.x == x && GetPosition(c.Item2.Identifier)?.y == y);
                        if (cell != null)
                        {
                            var position = GetPosition(cell.Item2.Identifier);
                            var cellItem = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                            int currentRowSpan = int.Parse(cellItem.RowSpan ?? "1");
                            int currentColSpan = int.Parse(cellItem.ColSpan ?? "1");
                            // Update the maximum rowSpan and colSpan
                            rowSpan = Math.Max(rowSpan, x - minX.Value + currentRowSpan);
                            colSpan = Math.Max(colSpan, y - minY.Value + currentColSpan);
                        }
                    }
                }
                return Tuple.Create(rowSpan, colSpan);
            }
            return null;
        }

        //1. Height 2.Width
        private Tuple<double, double>? CalculateDimensions(List<Tuple<int, ScreenLayoutDetailsModel>> cells)
        {
            try
            {
                var dragList = GetConfigBaseDragModelOnCurrentTab();
                var actDragList = new List<Tuple<int, Column>>();

                cells.ForEach((item) =>
                {
                    var position = GetPosition(item.Item2.Identifier);
                    var column = dragList.FirstOrDefault((dragModel) => int.Parse(dragModel.Row) == position.x).Columns.FirstOrDefault((cell) => cell.column == position.y);
                    if (column != null)
                        actDragList.Add(Tuple.Create(position.x, column));
                });

                var actDragItem = actDragList.FirstOrDefault();
                var totalHeight = 0.0;
                var totalWidth = 0.0;

                actDragList.ForEach((item) =>
                {
                    if (item.Item1 == actDragItem.Item1)
                    {
                        totalWidth += item.Item2.Width;
                    }

                    if (item.Item2.column == actDragItem.Item2.column)
                    {
                        totalHeight += item.Item2.Height;
                    }
                });

                return Tuple.Create(totalHeight, totalWidth);

            }
            catch (Exception e)
            {
                return null;
            }


        }

        public Position? GetPosition(string identifier)
        {
            try
            {
                var positionArray = identifier.ToCharArray();
                if (positionArray.Length == 2)
                {
                    return new Position(int.Parse(positionArray[0].ToString()), int.Parse(positionArray[1].ToString()));
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        private async Task OnClickOfDelete()
        {
            if (IsItemSelected())
            {
                return;
            }
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                 { dialog => dialog.ContentText, Strings.ResetWidgetAlertMessage },
                 { dialog => dialog.PositiveBtnTxt, Strings.Reset },
                 { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                 { dialog => dialog.IsShowNegativeButton, true},
                 { dialog => dialog.DialogTitle, Strings.ResetWidget},
                 { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService?.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                var _selectedItems = GetSelectedItems();
                _selectedItems.ForEach((item) => ResetScreenLayoutWidgetConfigs(item.Item2));
                DisableSlider();
                await UpdateMergedButtonState();
                DropContainer.Refresh();
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        public async Task UpdateMergedButtonState()
        {
            await Task.Run(() =>
            {
                var selectedItems = GetSelectedItems();
                if (selectedItems == null || selectedItems.Count == 0)
                {
                    IsUnMergeButtonDisabled = true;
                    IsMergeButtonDisabled = true;
                }
                else if (selectedItems.Count <= 1)
                {
                    IsMergeButtonDisabled = true;
                    UpdateUnMergeButtonState(selectedItems);
                }
                else
                {
                    IsMergeButtonDisabled = (DetectShape(selectedItems) == false);
                    UpdateUnMergeButtonState(selectedItems);
                }
            });

            await InvokeAsync(StateHasChanged);
        }

        public void UpdateUnMergeButtonState(List<Tuple<int, ScreenLayoutDetailsModel>> list)
        {
            var dragList = GetConfigBaseDragModelOnCurrentTab();
            var IsUnMergeDisable = false;
            if (list.Count == 0)
            {
                IsUnMergeButtonDisabled = true;
                return;
            }
            for (int x = 0; x < list.Count; x++)
            {
                var item = list[x];
                var pos = GetPosition(item.Item2.Identifier);
                var dragModel = dragList.FirstOrDefault((cell) => int.Parse(cell.Row) == pos.x);
                var column = dragModel.Columns.FirstOrDefault((column) => column.column == pos.y);
                if (int.Parse(column.RowSpan) == 1 && int.Parse(column.ColSpan) == 1)
                {
                    IsUnMergeDisable = true;
                    break;
                }
            }
            IsUnMergeButtonDisabled = IsUnMergeDisable;
        }

        public string GetUnMergeButtonOpacity()
        {
            return IsUnMergeButtonDisabled == false ? "positive-green-enabled-button px-4" : "positive-green-disabled-button px-4";
        }

        private string GetMergeButtonOpacity()
        {
            return IsMergeButtonDisabled == false ? "positive-green-enabled-button px-4" : "positive-green-disabled-button px-4";
        }

        private string GetDeleteButtonOpacity()
        {
            return IsItemSelected() == true ? "error-red-disabled-button px-4" : "error-red-enabled-button px-4";
        }

        /// <summary>
        /// This method will reset the object which is passed in the method.
        /// 
        /// This method will make grid block visible like add widget.
        /// It is being called from reset feature as well as from merge feature.
        /// </summary>
        /// <param name="layout"></param>
        private void ResetScreenLayoutWidgetConfigs(ScreenLayoutDetailsModel layout)
        {
            // While resetting the cell, if user has uploaded any image, then delete that image
            if (!string.IsNullOrEmpty(layout.UploadedMediaId))
            {
                UploadedImageIdsToBeDeleted.Add(layout.UploadedMediaId);
            }

            layout.WidgetId = 0;
            layout.WidgetName = string.Empty;
            layout.WidgetImage = string.Empty;
            layout.CartObj = null;
            layout.ItemListObj = null;
            layout.HeaderObj = null;
            layout.PageNavigationObj = null;
            layout.TextObj = null;
            layout.UploadedMediaId = null;
            layout.IsItemSelected = false;
            layout.LayoutSwitchModel = null;
        }

        /// <summary>
        /// Deletes an uploaded image from the server using the provided image ID.
        /// </summary>
        /// <param name="uploadedMediaId">
        /// The unique identifier of the uploaded image to be deleted.
        /// </param>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation.
        /// </returns>
        /// <remarks>
        /// This method calls the <c>ImageDelete</c> API to delete the image. 
        /// If the operation is successful, a success message is logged to the console.
        /// </remarks>
        private async Task DeleteUploadedImage(string uploadedMediaId)
        {
            var imageDeleteResponse = await TerminalData.DataApi.ImageDelete(new() { ImageId = uploadedMediaId });
            if (imageDeleteResponse.IsSuccess)
            {
                Console.WriteLine("Image deleted successfully.");
            }
        }

        public async Task OnClickOfUnMerge()
        {
            if (IsUnMergeButtonDisabled)
            {
                return;
            }
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, Strings.UnmergeAlertMsg },
                { dialog => dialog.PositiveBtnTxt, Strings.Unmerge },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, Strings.UnmergeCells},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService?.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                await UnmergeCells();
                DisableSlider();
            }
            else
            {
                confirmationDialog.Close();
            }

        }

        public async Task UnmergeCells()
        {
            var selectedItems = GetSelectedItems();
            var selectedDragModels = GetConfigBaseDragModelOnCurrentTab();
            var layout = GetConfigBasedOnCurrentTab().DeviceTabScreenLayoutList;

            List<Tuple<int, Column?>> list = new List<Tuple<int, Column?>>();

            selectedItems?.ForEach((item) =>
            {
                ResetScreenLayoutWidgetConfigs(item.Item2);
                item.Item2.IsItemSelected = false;
                var position = GetPosition(item.Item2.Identifier);
                var dragModel = selectedDragModels.FirstOrDefault((dragModel) => int.Parse(dragModel.Row) == (position.x));
                if (dragModel != null)
                {
                    list.Add(Tuple.Create(position.x, dragModel.Columns.FirstOrDefault((cell) => cell.column == position.y)));
                }
            });
            List<Tuple<int, Column>> MissingBlocks = new List<Tuple<int, Column>>();

            list.ForEach(cell =>
            {

                var colSpan = int.Parse(cell.Item2.ColSpan); //3
                var rowSpan = int.Parse(cell.Item2.RowSpan); //3
                var totalBlocks = colSpan * rowSpan;

                if (totalBlocks > 1)
                {
                    //This is merged cell.
                    var x = cell.Item1; //3
                    var y = cell.Item2.column; //0
                                               //  var removeExtraWidth = (4 * (colSpan - 1));
                                               //var removeExtraHeight = (4 * (rowSpan - 1));
                    var newHeight = cell.Item2.Height;
                    var newWidth = cell.Item2.Width;
                    newHeight = newHeight / rowSpan;
                    newWidth = newWidth / colSpan;

                    for (int row = x; row < x + rowSpan; row++)
                    {
                        for (int col = y; col < y + colSpan; col++)
                        {
                            var itemExist = selectedDragModels[row].Columns.Find((cell) => cell.column == col);

                            if (itemExist == null)
                            {
                                MissingBlocks.Add(Tuple.Create(row, new Column()
                                {
                                    column = col,
                                    Height = newHeight,
                                    Width = newWidth,
                                    RowSpan = "1",
                                    ColSpan = "1"
                                }));
                            }
                            /*else if((itemExist.Height == 0.0 && itemExist.Width == 0.0))
                            {
                                itemExist.column = col;
                                itemExist.Height = newHeight;
                                itemExist.Width = newWidth;
                                itemExist.RowSpan = "1";
                                itemExist.ColSpan = "1";
                            }*/
                        }
                    }
                    cell.Item2.ColSpan = "1";
                    cell.Item2.RowSpan = "1";
                    cell.Item2.Height = newHeight;
                    cell.Item2.Width = newWidth;
                }
            });
            MissingBlocks.ForEach((block) =>
            {
                try
                {
                    Console.WriteLine($"Item Added{block.Item1}{block.Item2}");
                    selectedDragModels[block.Item1].Columns.Insert(block.Item2.column, block.Item2);
                }
                catch (Exception e)
                {
                    selectedDragModels[block.Item1].Columns.Add(block.Item2);
                }
                //Added the sort here so that the cells is remain in the order of position.
                selectedDragModels[block.Item1].Columns.Sort((a, b) => a.column.CompareTo(b.column));

                var identifier = $"{block.Item1}{block.Item2.column}";

                var screenModel = layout.FirstOrDefault((item) => item.Identifier.Equals(identifier));
                if (screenModel == null)
                {
                    layout.Add(new()
                    {
                        Identifier = identifier
                    });
                }
            });
            IsUnMergeButtonDisabled = true;
            await InvokeAsync(StateHasChanged);
            DropContainer.Refresh();
        }

        private async Task OnClickOfMerge()
        {
            if (IsMergeButtonDisabled)
            {
                return;
            }
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, Strings.MergeAlertMsg },
                { dialog => dialog.PositiveBtnTxt, Strings.merge },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, Strings.MergeCell},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService?.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result != null && !result.Canceled)
            {
                await MergeCells();
                await ReinitializeList();
            }
            else
            {
                confirmationDialog.Close();
            }

        }

        private async Task ReinitializeList()
        {
            var enumValue = CurrentSelectedDeviceTypeEnum;
            await OnClickOfTab(ScreenLayoutDeviceTypeEnum.Mobile);
            await OnClickOfTab(enumValue);
        }

        private async Task MergeCells()
        {
            await Task.Run(async () =>
            {
                //fetch the selected item list
                var _selectedItems = GetSelectedItems();
                if (_selectedItems != null)
                {
                    if (DetectShape(_selectedItems))
                    {
                        var spans = CalculateSpan(_selectedItems);
                        var dimensions = CalculateDimensions(_selectedItems);
                        var topLeftCell = GetTopLeftCell(_selectedItems);
                        if (topLeftCell != null)
                        {
                            var dragModels = GetConfigBaseDragModelOnCurrentTab();
                            var position = GetPosition(topLeftCell.Item2.Identifier);
                            if (position != null && spans != null)
                            {
                                var RowCell = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                                if (RowCell != null)
                                {
                                    RowCell.ColSpan = spans.Item2.ToString();
                                    RowCell.RowSpan = spans.Item1.ToString();

                                    if (dimensions != null)
                                    {
                                        RowCell.Height = dimensions.Item1;
                                        RowCell.Width = dimensions.Item2;
                                    }
                                    else
                                    {
                                        RowCell.Height = spans.Item1 * AddWidgetBlockHeightWidth;
                                        RowCell.Width = spans.Item2 * AddWidgetBlockHeightWidth;
                                    }

                                }
                                var configLayout = GetConfigBasedOnCurrentTab();
                                var layout = configLayout.DeviceTabScreenLayoutList;

                                //Here we have to remove the unnecessary items.
                                for (int i = 0; i < _selectedItems.Count; i++)
                                {
                                    var _position = GetPosition(_selectedItems[i].Item2.Identifier);
                                    if (_position != null)
                                    {
                                        if (!topLeftCell.Item2.Identifier.Equals(_selectedItems[i].Item2.Identifier)) //Here we have to exclude the cell which is going to be use as a merge cell.
                                        {
                                            layout.RemoveAll((item) => item.Identifier.Equals(_selectedItems[i].Item2.Identifier));
                                            try
                                            {
                                                // var item = dragModels[_position.x].columns.Find((item) => item.column == _position.y);
                                                dragModels[_position.x].Columns.RemoveAll((item) => item.column == _position.y);
                                                //FillEmptyRows(dragModels,configLayout);
                                            }
                                            catch (Exception ex)
                                            {
                                                Console.WriteLine(ex.ToString);
                                            }
                                        }
                                    }
                                }
                                ResetScreenLayoutWidgetConfigs(topLeftCell.Item2);
                            }
                        }
                        await UpdateMergedButtonState();
                        InvokeAsync(StateHasChanged);
                        DropContainer.Refresh();
                    }
                }
                else
                {
                    return;
                }
            });
        }

        private void FillEmptyRows(List<DragModel> list,DeviceTypeScreenLayoutConfiguration configLayout)
        {
            Parallel.ForEach(list, (dragModel) =>
            {
                if (dragModel.Columns.Count == 0)
                {
                    dragModel.Columns.Add(new Column()
                    {
                        RowSpan = "1",
                        ColSpan = "1",
                        Height = 0.0,
                        Width = 0.0
                    });
                }
            });
            
        }

        /// <summary>
        /// This method used for validate user input.
        /// </summary>
        /// <returns></returns>
        private async Task<bool> ValidateInputs()
        {
            bool status = true;
            try
            {
                IsErrorForProperName = false;

                // Trim the data and save it back to the object
                DashboardLayoutDetailModel.Name = DashboardLayoutDetailModel.Name.Trim();
                DashboardLayoutDetailModel.Description = DashboardLayoutDetailModel.Description.Trim();

                if (string.IsNullOrEmpty(DashboardLayoutDetailModel.Name))
                {
                    status = false;
                    IsErrorForProperName = true;
                    NameFieldValidationMessage = string.Format(Strings.PleaseEnter, Strings.Name); ;
                    return status;
                }

                // Check whether we have button layout with same name or not
                var dashboardLayoutNameResponseWrapper = await TerminalData.DataApi.ScreenLayoutSearch(new ScreenLayoutSearchRequest
                { SearchBy = $"\"{DashboardLayoutDetailModel.Name}\"" });

                // Filter out the current record if user is editing the record, since server returns all the records
                var filteredDashboardLayoutConfigs = dashboardLayoutNameResponseWrapper.Data?
                    .Where(dashboardLayoutConfig => dashboardLayoutConfig.ScreenLayoutId != DashboardLayoutId)
                    .ToList() ?? new();

                if (filteredDashboardLayoutConfigs.Any())
                {
                    status = false;
                    IsErrorForProperName = true;
                    NameFieldValidationMessage = Strings.DashboardLayoutNameAlreadyExist;
                    await InvokeAsync(StateHasChanged);
                }

                return status;
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
            return status;
        }

        /// <summary>
        /// This method used for go back.
        /// </summary>
        public void OnBackClick()
        {
            NavigateBackToListingScreen();
        }

        /// <summary>
        /// This method will be called when there any tap performed on the tab view.
        /// 
        /// This tab view is the general component.
        /// </summary>
        /// <param name="deviceTypeEnum"></param>
        private async Task OnClickOfTab(ScreenLayoutDeviceTypeEnum deviceTypeEnum)
        {
            ResetItemSelection();
            DisableSlider();
            CurrentSelectedDeviceTypeEnum = deviceTypeEnum;
            var screenLayout = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)deviceTypeEnum);
            if (screenLayout != null)
            {
                //here we need to do add the data in the list for the added list.
                UpdateRowsAndColumn(screenLayout.Rows, screenLayout.Columns);
                await Task.Run(() =>
                {
                    // UpdateCopyScreenLayoutList(screenLayout.DeviceTypeScreenConfigId);
                    ResetSelectedScreenToCopyInstance();
                    InvokeAsync(StateHasChanged);
                });
            }
            DropContainer.Refresh();
        }

        /// <summary>
        /// This method will reset the instance of SelectedDeviceTypeScreenToCopy
        /// </summary>
        private void ResetSelectedScreenToCopyInstance()
        {
            SelectedDeviceTypeScreenToCopy = null;
        }

        /// <summary>
        /// This method updates the list of copy layout from
        /// 
        /// Upon changes performed when tapped on any of the tab on screen,
        /// The copy layout from list needs to be updated as current selected
        /// tab's configured layout will not be present in the list.
        /// 
        /// Also Re-arranging the list to make current screens on top.
        /// </summary>
        /// <param name="configIdToSkip">
        /// This param will contain the Id of the layout config instance which
        /// needs to be skipped when filling the Copy layout list.
        /// </param>
        private void UpdateCopyScreenLayoutList(string configIdToSkip)
        {
            // if (string.IsNullOrEmpty(configIdToSkip)) return;
            // var configIds = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList.Select(item => item.DeviceTypeScreenConfigId).ToList();
            // CopyFromScreenLayout.DeviceTypeConfigList.RemoveAll(item => configIds?.Contains(item.DeviceTypeScreenConfigId) == true);
            // CopyFromScreenLayout.DeviceTypeConfigList.AddRange(DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList ?? []);
            // CopyFromScreenLayout.DeviceTypeConfigList.RemoveAll(item => item.DeviceTypeScreenConfigId == configIdToSkip);
            //
            // CopyFromScreenLayout.DeviceTypeConfigList.Reverse();
            // ResetSelectedScreenToCopyInstance();
        }

        /// <summary>
        /// This method is called when tapped on any of the screen layout block to add widget.
        /// 
        /// This method also will be called upon tap of any checkbox present on the UI of add
        /// widget.
        /// 
        /// This method will set the flag in the listing model.
        /// 
        /// Here DropContainer is set refresh as there is an open issue with mudblazor's dropzone,
        /// as we change any param within the listing bound to dropzone, then UI is not immidiatly 
        /// updated, when tried dragging the component, it will only update then.
        /// 
        /// Link: https://github.com/MudBlazor/MudBlazor/issues/4642
        /// </summary>
        /// <param name="screenDetail">
        /// This param is the model instance provided by the razor component. This is model
        /// on whose UI, the user has clicked.
        /// </param>
        /// <param name="isSelected">
        /// This is the updated flag indicating the operation performed i.e. either select or unselect.
        /// true = Selected.
        /// false = Unselected.
        /// </param>
        public async void UpdateSelectionInList(ScreenLayoutDetailsModel screenDetail)
        {
            screenDetail.IsItemSelected = screenDetail.IsItemSelected == true ? false : true;
            await UpdateMergedButtonState();
            DropContainer.Refresh();
            await Task.Run(() => UpdateHeightWidthSlider());
        }

        public async Task UpdateHeightWidthSlider()
        {
            await Task.Run(() =>
            {
                if (CurrentSelectedDeviceTypeEnum == ScreenLayoutDeviceTypeEnum.Mobile)
                {
                    // Disable height and width slider.
                    DisableSlider();
                    InvokeAsync(StateHasChanged);
                    return;
                }

                var selectedItems = GetSelectedItems();

                if (selectedItems?.Count > 1)
                {
                    // Disable height and width slider.
                    DisableSlider();
                    InvokeAsync(StateHasChanged);
                    return;
                }

                var screenDetail = selectedItems?.FirstOrDefault();

                if (screenDetail != null)
                {
                    UpdateSliderSelection(screenDetail.Item2);
                }
                else
                {
                    // Disable height and width slider.
                    DisableSlider();
                }

                InvokeAsync(StateHasChanged);
            });
        }

        private void UpdateSliderSelection(ScreenLayoutDetailsModel screenDetail)
        {
            //Enable height and width slider basesd on respective cell either selected is row or column.
            var position = GetPosition(screenDetail.Identifier);
            if (position != null)
            {
                var cell = GetConfigBaseDragModelOnCurrentTab().FirstOrDefault((row) => int.Parse(row.Row) == position.x)?.Columns.FirstOrDefault((cell) => cell.column == position.y);
                if (cell != null && (int.Parse(cell.RowSpan) > 1 || int.Parse(cell.ColSpan) > 1))
                {
                    if (cell.Height > cell.Width && cell.RowSpan == SelectedRows)  //Width > height Enable SliderWidth
                    {
                        //This is to enable the height slider.
                        DisableHeight = true;
                        DisableWidth = false;
                        sliderWidth = cell.Width;
                    }
                    else if (cell.Height < cell.Width && cell.ColSpan == SelectedColumns)  //Height > Width Enable SliderHeight
                    {
                        DisableWidth = true;
                        DisableHeight = false;
                        sliderHeight = cell.Height;
                    }
                    else
                    {
                        DisableSlider();
                    }
                }
                else
                {
                    DisableSlider();
                }
            }
        }

        public void DisableSlider()
        {
            DisableHeight = true;
            DisableWidth = true;
            sliderHeight = GetMinHeight();
            sliderWidth = GetMinWidth();
        }

        private String GetTableStyle()
        {
            var totalWidth = ((AddWidgetBlockHeightWidth) * selectedColumns) + (selectedColumns * 4);
            var totalHeight = ((AddWidgetBlockHeightWidth) * selectedRows) + (selectedRows * 4);
            return $"height:{totalHeight}px;width:{totalWidth}px";
        }

        /// <summary>
        /// This function provides the style for the Add widget UI block.
        /// 
        /// Kept this method and style dynamic to support the merging functionality's support.
        /// 
        /// AddWidgetBlockHeightWidth is added as class level constant to define the height and 
        /// width of the block.
        /// </summary>
        /// <param name="isItemSelected">
        /// This method requires the next stage of selection in form of boolean.
        /// true = Selected.
        /// false = Unselected.
        /// </param>
        /// <returns>
        /// Based on the available parameter, if true, it will return the selected style in form
        /// of a string to the calling razor component.
        /// 
        /// else it will return the unselected style of of the razor component in the form of string.
        /// </returns>
        private string GetAddWidgetBlockStyle(bool isItemSelected, string identifier, ScreenLayoutDetailsModel screenLayoutDetailsModel)
        {
            var dragModels = GetConfigBaseDragModelOnCurrentTab();
            var txtStyle = $"position: relative;overflow:hidden;border-width: 2px; border-radius: 2px; min-height:10px;min-width:10px;";

            try
            {
                var position = GetPosition(identifier);
                if (dragModels.Count > position.x)
                {
                    var cell = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                    if (cell != null)
                    {
                        var ColSpan = int.Parse(cell.ColSpan);
                        var RowSpan = int.Parse(cell.RowSpan);
                        var Width = cell.Width + (4 * (ColSpan - 1));
                        var Height = cell.Height + (4 * (RowSpan - 1));

                        screenLayoutDetailsModel.Height = cell.Height;
                        screenLayoutDetailsModel.Width = cell.Width;
                        txtStyle = txtStyle + $" height:{Height}px; width: {Width}px;";
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }

            if (isItemSelected)
            {
                txtStyle = txtStyle + $" border-color: {AppColors.SecondaryGreen};";
            }
            else
            {
                txtStyle = txtStyle + $" border-color: {AppColors.BorderColor};";
            }

            return txtStyle;

        }

        private string GetTdBlockStyle(Column cell)
        {
            var txtStyle = $"";
            try
            {
                if (cell != null)
                {

                    txtStyle = txtStyle + $" height:{cell.Height}px; width: {cell.Width}px;";
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            return txtStyle;
        }

        private string GetAddWidgetCheckBoxStyle(string identifier)
        {
            var marginLeft = 100.00;
            var marginTop = 100.00;
            var dragModels = GetConfigBaseDragModelOnCurrentTab();

            try
            {
                var position = GetPosition(identifier);
                if (position != null)
                {
                    if (dragModels.Count > position.x)
                    {
                        var cell = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                        if (cell != null)
                        {
                            var ColSpan = (double.Parse(cell.ColSpan));
                            var RowSpan = (double.Parse(cell.RowSpan));
                            marginTop = (cell.Height) - 30;//(4 * (RowSpan - 1)
                            marginLeft = (cell.Width) - 30;//(4 * (ColSpan - 1)
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
            return $"position: absolute; justify-content:end; align-content:end; margin-left: {marginLeft}px; margin-top: {marginTop}px;";
        }

        private string GetAddWidgetButtonStyle(string identifier)
        {
            var dragModels = GetConfigBaseDragModelOnCurrentTab();
            var txtStyle = $"position: absolute; justify-content: center; align-content:center;overflow:hidden;";

            try
            {
                var position = GetPosition(identifier);
                if (position != null)
                {
                    if (dragModels.Count > position.x)
                    {
                        var cell = dragModels[position.x].Columns.Find((item) => item.column == position.y);
                        if (cell != null)
                        {
                            var ColSpan = (int.Parse(cell.ColSpan));
                            var RowSpan = int.Parse(cell.RowSpan);
                            txtStyle = txtStyle + $"height:{cell.Height}px; width:{cell.Width}px;";
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }

            return txtStyle;
        }

        /// <summary>
        /// Fetches and updates the button layout names for all ItemList widgets in each device type screen configuration.
        /// For each ItemList cell, it retrieves the associated ButtonLayout name asynchronously and updates the UI accordingly.
        /// </summary>
        private async Task FetchButtonLayoutDetails()
        {
            var deviceTypeScreenConfigList = DashboardLayoutDetailModel.LayoutData?.DeviceTypeScreenConfigList ?? [];
            for (int index = 0; index < deviceTypeScreenConfigList.Count; index++)
            {
                var deviceTypeScreenConfig = deviceTypeScreenConfigList[index];

                var itemListConfiguredCells = deviceTypeScreenConfig
                    .DeviceTabScreenLayoutList
                    .Where(layoutDetail => layoutDetail.WidgetId == (int)ScreenLayoutAddWidgetEnum.ItemList)
                    .ToList();

                foreach (var item in itemListConfiguredCells)
                {
                    item.ItemListObj.ButtonLayoutName = Strings.Fetching;
                }

                var buttonLayoutIds = itemListConfiguredCells
                    .Select(layoutDetails => layoutDetails.ItemListObj?.ButtonLayoutId)
                    .Where(buttonLayoutId => !string.IsNullOrEmpty(buttonLayoutId))
                    .ToList();

                if (buttonLayoutIds.Any())
                {
                    // 1. Create the tasks
                    var fetchButtonLayoutNamesTasks = buttonLayoutIds
                        .Select(buttonLayoutId => TerminalData.DataApi.ButtonLayoutGet<ButtonLayoutConfigModel>(
                            new() { ButtonLayoutId = buttonLayoutId }))
                        .ToList();

                    // 2. Await all tasks in parallel
                    var results = (await Task.WhenAll(fetchButtonLayoutNamesTasks)).Select(result => result.Data?.ToButtonLayoutDetailModel()).ToList();

                    // 3. Access the results
                    for (int iIndex = 0; iIndex < itemListConfiguredCells.Count; iIndex++)
                    {
                        var item = itemListConfiguredCells[iIndex];
                        item.ItemListObj.ButtonLayoutName = results[iIndex].Name;
                    }
                }
            }

            // 4. Update the UI
            DropContainer?.Refresh();
        }
    }

    public class Position
    {
        public int x, y;

        public Position(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public override string ToString()
        {
            return $"{x}{y}";
        }
    }
}
