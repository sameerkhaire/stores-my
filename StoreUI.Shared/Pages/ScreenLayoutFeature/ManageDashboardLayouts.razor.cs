using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Screen;
using StoresUI.Shared;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;

namespace StoreUI.Pages.Pages.ScreenLayoutFeature
{
    public partial class ManageDashboardLayouts : AuthPageBase
    {
        [Inject] ISnackbar? SnackbarService { get; set; }
        [Inject] IDialogService DialogService { get; set; }
        [Inject] NavigationManager navigationManager { get; set; }
        [Inject] IJSRuntime JSRuntime { get; set; }

        public bool IsListViewVisible { get; set; } = true;

        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;

        // List<ScreenLayoutListModel> ScreenLayoutListModelList = new();

        List<DashboardLayoutDetail> DashboardLayoutConfigs = new();
        
        private int CurrentPage = 1;
        private int RowsPerPage = 10;
        private int NumberOfPages;

        /// <summary>
        /// This method used for initialize and calling method.
        /// </summary>
        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.ManageDashboard;   
            }
            await FetchDashboardLayoutConfigs(0);
        }

        private static string GetEditDashboardLayoutName(string action, DashboardLayoutDetail layout) => $"{action} {layout.Name}";

        /// <summary>
        /// This method used for display added screen layout items.
        /// </summary>
        /// 
        private async Task FetchDashboardLayoutConfigs(int page)
        {
            if (IsShowLoader) { 
               SetLoading();
            }

            page = Math.Max(0, (page - 1) * RowsPerPage);
            ScreenLayoutSearchRequest request = new ScreenLayoutSearchRequest()
            {
                Limit = RowsPerPage,
                Offset = page,
                Order = 1,
                ReturnCount = true,
                SearchBy = SearchText,
            };
            
            var responseWrapper = await TerminalData.DataApi.ScreenLayoutSearchDetail<ScreenLayoutListModel>(request);
            var response = responseWrapper.Data ?? [];

            NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)(responseWrapper.TotalCount ?? 0) / RowsPerPage));

            DashboardLayoutConfigs.Clear();
            DashboardLayoutConfigs.AddRange(response.Select(dashboardLayoutConfig => new DashboardLayoutDetail(dashboardLayoutConfig)));
            if (IsShowLoader)
            {
                SetLoading(false);
            }
            await InvokeAsync(StateHasChanged);
        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }
        private async Task OnSearchTextChanged(string searchText)
        {
            try { 
                SearchText = searchText;
                CurrentPage = 1;
                IsShowLoader = false;
                await FetchDashboardLayoutConfigs(CurrentPage);
               
            }catch(Exception ex)
            {
                string msg = ex.Message;
            }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// This method used for delete added screen layout.
        /// </summary>
        /// <param name="dashboardLayoutConfig"></param>
        /// <returns></returns>
        public async Task OnDeleteOfScreenLayoutItem(DashboardLayoutDetail dashboardLayoutConfig)
        {
            try
            {
                var parameters = new DialogParameters<StoreGeneralDialog>
                {
                    { dialog => dialog.IsShowNegativeButton, true},
                    { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                    { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                    { dialog => dialog.DialogTitle, Strings.DeleteDashboardLayoutDialogTitle},
                    { dialog => dialog.ContentText, Strings.DeleteDashboardLayoutConfirmationTxt },
                };

                var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

                var result = await confirmationDialog.Result;
                if (result is { Canceled: false })
                {
                    await IsBusyFor(async () =>
                    {
                        await DeleteScreenLayoutItem(dashboardLayoutConfig);
                    });
                }
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
        }

        private async Task DeleteScreenLayoutItem(DashboardLayoutDetail dashboardLayoutConfig)
        {
            if (!string.IsNullOrEmpty(dashboardLayoutConfig.ScreenLayoutId))
            {
                var responseWrapper = await TerminalData.DataApi
                    .ScreenLayoutDelete(new ScreenLayoutIdRequest
                        { ScreenLayoutId = dashboardLayoutConfig.ScreenLayoutId });

                string? actionMessage = null;
                var severity = Severity.Error;
                var icon = Icons.Material.Outlined.Error;
                if (responseWrapper.IsSuccess)
                {
                    // Uncomment below line of code if we want to show server message in case of successful action
                    // severity = Severity.Success;
                    // icon = Icons.Material.Outlined.Check;
                    // actionMessage = responseWrapper.Data?.Message;
                    DashboardLayoutConfigs.Remove(dashboardLayoutConfig);
                    if (DashboardLayoutConfigs.Count == 0 && CurrentPage > 1)
                    {
                        CurrentPage--;
                    }

                    await FetchDashboardLayoutConfigs(CurrentPage);
                }
                else
                {
                    severity = Severity.Error;
                    icon = Icons.Material.Outlined.Error;
                    actionMessage = responseWrapper.Error?.Message;
                }

                if (!string.IsNullOrEmpty(actionMessage) && SnackbarService != null)
                {
                    SnackbarService.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
                    SnackbarService.Add(actionMessage, severity, config => { config.Icon = icon; });
                }
            }
        }



        /// <summary>
        /// This method used for edit added screen layout details.
        /// </summary>
        /// <param name="dashboardLayoutConfig"></param>
        /// <returns></returns>
        public void OnEditOfScreenLayoutItem(DashboardLayoutDetail dashboardLayoutConfig)
        {
            navigationManager.NavigateTo($"/adddashboardlayout?id={dashboardLayoutConfig.ScreenLayoutId}");
        }

        /// <summary>
        /// This method used for navigate on under development page.
        /// </summary>
        public void OnAddScreenLayout()
        {
            try
            {
                navigationManager.NavigateTo($"/adddashboardlayout");
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
        }

        /// <summary>
        /// This method used for change grid icon to list icon.
        /// </summary>
        private void ToggleGridToListView()
        {
            IsListViewVisible = !IsListViewVisible;
        }

        /// <summary>
        /// This method use for delete added screen layout.
        /// </summary>
        /// <param name="dashboardLayoutConfig"></param>
        /// <returns></returns>
        private async Task OnDeleteOfScreenLayout(DashboardLayoutDetail dashboardLayoutConfig)
        {
            try
            {
                var parameters = new DialogParameters<StoreGeneralDialog>
                {
                    { dialog => dialog.IsShowNegativeButton, true},
                    { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                    { dialog => dialog.NegativeBtnTxt, Strings.Cancel },
                    { dialog => dialog.DialogTitle, Strings.DeleteDashboardLayoutDialogTitle},
                    { dialog => dialog.ContentText, Strings.DeleteDashboardLayoutConfirmationTxt },

                };

                var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

                var result = await confirmationDialog.Result;
                if (result != null && !result.Canceled)
                {
                    if (dashboardLayoutConfig != null)
                    {
                        DashboardLayoutConfigs.Remove(dashboardLayoutConfig);
                    }
                }
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
        }
        private async void PageChanged(int i)
        {
            try
            {
                SetLoading();
                CurrentPage = i;
                await FetchDashboardLayoutConfigs(CurrentPage);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
            }
            finally
            {
                SetLoading(false);
            }
        }
        private string GetWidth()
        {
            if (AppConstants.ScreenSize == (int)ScreenLayoutDeviceTypeEnum.Web)
            {
                return $"{(AppConstants.ScreenWidth / 2) - 50}px";
            }
            else
            {
                return $"{(AppConstants.ScreenWidth) - 80}px";
            }
        }

        /// <summary>
        /// This method obtains the list of all configuration widgets based on the current 
        /// enum.
        /// 
        /// From the same list, it provides the list of dragmodels which are going to configured
        /// in the table.
        /// </summary>
        /// <returns></returns>
        private List<DragModel> GetConfigBaseDragModelOnCurrentTab(List<DeviceTypeScreenLayoutConfiguration> list)
        {
            var screenLayout = GetConfigBasedOnCurrentTab(list);
            if (screenLayout.DeviceTabScreenLayoutList.Any())
            {
                return screenLayout.DragModels;
            }
            else
            {
                return new List<DragModel>();
            }
        }
        /// <summary>
        /// This method obtains the list of all configuration widgets based on the current 
        /// enum.
        /// </summary>
        /// <returns></returns>
        private DeviceTypeScreenLayoutConfiguration GetConfigBasedOnCurrentTab(List<DeviceTypeScreenLayoutConfiguration> list)
        {
            var screenLayout = list.FirstOrDefault(item => item.DeviceType == (int)AppConstants.ScreenSize);
            return screenLayout ?? new();
        }

        /// <summary>
        ///  this method will return the style of table data based on the cell and list of configurations. and also height and width of the cell.
        /// </summary>
        /// <param name="cell"></param>
        /// <param name="list"></param>
        /// <returns></returns>
        private (string,int,int) GetTableDataStyle(Column cell, DeviceTypeScreenLayoutConfiguration layout)
        {
            var calculatedHeightAndWidth = GetCalculatedHeightAndWidth(cell.Height, cell.Width,  layout);
            var width = calculatedHeightAndWidth.Item2; // for extra width removal
            var height = calculatedHeightAndWidth.Item1;
            if (cell.CellLayoutDetails.WidgetId != 0)
            {
                return ($"height: {height}px; width: {width}px; border: none; background-color:{AppColors.White}; padding: 0px;",height,width);
            }
            return ($"height: {height}px; width: {width}px; border:none; padding: 0px;",height,width);
        }
        private string GetDivTableDataStyle(Column cell, DeviceTypeScreenLayoutConfiguration layout)
        {
            var size = GetCalculatedHeightAndWidth(cell.Height, cell.Width, layout);
            return $"height: {size.Item1 - 4}px; width: {size.Item2 - 8}px; overflow: auto;display:grid;place-content:center; background-color:white;";
        }
        private Tuple<int, int> GetCalculatedHeightAndWidth(double height, double width, DeviceTypeScreenLayoutConfiguration layout)
        {
            var totalHeight = layout.TotalViewPortHeight;
            var totalWidth = layout.TotalViewPortWidth;
            int calculatedHeight = (int)((480 * height) / totalHeight);
            int calculatedWidth = (int)(((AppConstants.ScreenSize == (int)ScreenLayoutDeviceTypeEnum.Web ? (AppConstants.ScreenWidth / 2) - 80 : (AppConstants.ScreenWidth - 104)) * width) / totalWidth);
            return Tuple.Create(calculatedHeight, calculatedWidth);
        }
        private async Task ObtainScreenEnumBasedOnBreakPoint(Breakpoint breakpoint)
        {
            await JS.InvokeVoidAsync("getDivDimensions", DotNetObjectReference.Create(this));
            switch (breakpoint)
            {
                case Breakpoint.Xs:
                    AppConstants.ScreenSize = (int)ScreenLayoutDeviceTypeEnum.Mobile;
                    break;
                case Breakpoint.Sm:
                case Breakpoint.Md:
                    AppConstants.ScreenSize = (int)ScreenLayoutDeviceTypeEnum.Tablet;
                    break;
                case Breakpoint.Lg:
                case Breakpoint.Xl:
                case Breakpoint.Xxl:
                    AppConstants.ScreenSize = (int)ScreenLayoutDeviceTypeEnum.Web;
                    break;
            }
            await InvokeAsync(StateHasChanged);
        }
        [JSInvokable]
        public void SetCalculatedDimensions(int height, int width)
        {
            AppConstants.ScreenHeight = height - 80;
            AppConstants.ScreenWidth = width - 16;

            Console.WriteLine("Screen Layout height: " + AppConstants.ScreenHeight);
            Console.WriteLine("Screen Layout width: " + AppConstants.ScreenWidth);
        }

        private bool HasAllPermissions(Permission[] permissions)
        {
            return TerminalData.DataApi.StoreUser.HasAllPermissions(permissions);
        }
        private bool HasAnyPermissions(Permission[] permissions)
        {
            return TerminalData.DataApi.StoreUser.HasAnyPermissions(permissions);
        }
    }
}
