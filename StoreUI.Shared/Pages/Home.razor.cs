using System.Net;
using Common.Utility.Barcode.Policy;
using Common.Utility.Comparers.Drawer;
using Common.Utility.Extensions.ScreenLayout;
using Common.Utility.Models.ScreenLayoutModels;
using EmbeddedApiInterface.Extensions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Nextended.Core.DeepClone;
using Nextended.Core.Extensions;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Color;
using StoreInterface.Models.Item;
using StoreInterface.Models.Terminal;
using StoreInterface.Models.Trans;
using StoresUI.Shared;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Components.Printer;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.MockServices;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Pages.CommonComponents.DashboardLayout;
using StoreUI.Pages.Pages.CommonComponents.ScreenLayout;
using StoreUI.Pages.Pages.Payment_Plugin;
using StoreUI.Pages.Services;
using StoreUI.Pages.Services.Drawer;
using static System.String;
using static StoreUI.Pages.Navigation.Routes;
using Position = StoreUI.Pages.Pages.ScreenLayoutFeature.Position;
using Strings = StoresUI.Shared.Resources.Strings;


namespace StoreUI.Pages.Pages
{
    /// <summary>
    /// Home page component for the Store UI.
    /// Handles dashboard layout, cart, barcode, and drawer logic.
    /// </summary>
    public partial class Home : AuthPageBase, IDisposable
    {
        // Indicates if screen dimensions have been calculated
        bool IsDimensionsCalculated = false;


        private readonly DrawerModelComparer _drawerModelComparer = new();

        // Stores the last scanned barcode text
        private string BarcodeText;

        // Stores the generated barcode image as a base64 string
        private string imageBase64;

        [Inject] public IAppStorageService? AppStorageService { get; set; }

        /// <summary>
        /// This param stores the references to storage service for session storage.
        /// </summary>
        [Inject]
        public IAppStorageService? SessionStorageService { get; set; }

        // Reference to the cart component
        private CartComponent _cartComponent { get; set; }

        [Inject] ISnackbar? Snackbar { get; set; }

        [Inject] public PendingBarcodeStore PendingBarcodeStore { get; set; } = default!;

        [CascadingParameter] public MudDialogInstance? MudDialog { get; set; }

        // Current device type enum based on screen size
        private ScreenLayoutDeviceTypeEnum CurrentEnumBasedOnScreen { get; set; } = ScreenLayoutDeviceTypeEnum.Web;

        [Inject] IBarcodeHelper BarcodeHelper { get; set; }
        [Inject] HomePageCallbackService HomePageActionCallback { get; set; }
        [Inject] SharedHeaderStateService? SharedHeaderStateService { get; set; }

        public List<CategoryModel>? CategoryList = null;

        public List<UnitModel> UnitList = null;

        // Terminal information for the current session
        private TerminalModel Terminal { get; set; } = new TerminalModel();

        //Layout configs
        private List<DashboardLayoutDetail> DashboardLayoutConfigs { get; set; } = [];

        private bool _pendingBarcodeHandled;

        // Currently selected dashboard layout configuration

        private DashboardLayoutDetail? SelectedDashboardLayoutConfig { get; set; }

        private bool _paymentWarmupStarted = false;

        private bool _isMakePaymentLoading = false;

        private bool _isOpeningPaymentDialog = false;

        private bool _paymentDialogOpen = false;

        private bool IsScannerWidgetAvailableForMobile { get; set; }
        private List<DashboardLayoutDetail> TerminalSpecificDashboardLayoutConfigs
        {
            get
            {
                var terminalSpecificDashboardLayoutConfigs = DashboardLayoutConfigs
                    .Where(dashboardLayoutConfig =>
                        Terminal.ScreenLayoutIds.Contains(dashboardLayoutConfig.ScreenLayoutId))
                    .ToList();

                return terminalSpecificDashboardLayoutConfigs;
            }
        }

        private bool IsDrawerOpen => DrawerService?.IsOpen ?? false;

        // Dashboard layout id with device type for unique identification
        public string DashboardLayoutIdWithDeviceType => $"{SelectedDashboardLayoutConfig?.ScreenLayoutId}-{(int)CurrentEnumBasedOnScreen}";

        // Cart summary fields
        private int TotalItems = 0;
        private int TotalQuantity = 0;
        private double TotalAmount = 0;

        // UI state for mobile cart and payment button
        private bool IsCartOpenForMobile = false;
        private bool IsInValidCart = false;

        private ScreenLayoutDetailsModel CartDetailModel { get; set; } = new();

        private ScreenLayoutDetailsModel ItemListingDetailModel { get; set; } = new();

        private List<ColorModel> _colors = new();
        public List<ColorModel>? AvailableColors { get => _colors; }

        private CarryOutMode _carryOutMode = TerminalData.DataApi.StoreUser.Terminal.TerminalConfig.CarryOutMode;
        private readonly bool _isCarryOutModeSetToBoth = TerminalData.DataApi.StoreUser.Terminal.TerminalConfig.CarryOutMode == CarryOutMode.Both;

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Home;
            }

            SetDocumentTitle();

            BarcodeHelper.BarcodeResultHandler -= BarcodeHelper_BarcodeResultHandler;
            BarcodeHelper.BarcodeResultHandler += BarcodeHelper_BarcodeResultHandler;

            HomePageActionCallback.OnCartItemUpdate -= HomePageActionCallback_OnCartItemUpdate;
            HomePageActionCallback.OnCartItemUpdate += HomePageActionCallback_OnCartItemUpdate;

            //  Kick off hidden payment preload ONCE (fire-and-forget)
            if (!_paymentWarmupStarted)
            {
                _paymentWarmupStarted = true;
                _ = StartPaymentWarmupAsync(); // do not await; keep home fast
            }

            var cartTask = GetCartList();
            var colorsTask = GetColors();

            var sequentialTask = Task.Run(async () =>
            {
                await FetchCurrentTerminalInfo();
                await FetchAvailableDashboardLayoutConfigs();
                await CheckDrawerStatus();
            });

            await Task.WhenAll(cartTask, colorsTask, sequentialTask);            
            await InvokeAsync(StateHasChanged);
        }

        private void HomePageActionCallback_OnCartItemUpdate(CartModel data)
        {
            UpdateMobileViewCartDetails(data);
        }

        private void SetDocumentTitle()
        {
            if(MainLayout != null) {
               string title =  Strings.AppName + "-" + MainLayout?.TenantName??Empty;
               JS.InvokeVoidAsync("setDocumentTitle", $"{title}");
            }
        }

        protected override void RegisterEvents()
        {
            base.RegisterEvents();

            if (SwitchLayoutService != null)
            {
                SwitchLayoutService.OnSelectedLayoutChanged += OnDashboardLayoutChanged;
            }
            
            if (DrawerService != null) 
                DrawerService.DrawerStateChanged += OnDrawerChanged;
        }

        private async Task OnDashboardLayoutChanged()
        {
            if(SwitchLayoutService == null)
                return;

            //how to close all the dialog here

            SelectedDashboardLayoutConfig =
                TerminalSpecificDashboardLayoutConfigs.FirstOrDefault(layoutConfig =>
                    layoutConfig.ScreenLayoutId == SwitchLayoutService.SelectedLayoutId);

            CheckIfScannerWidgetTobeShownForMobile();

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This will set the colors from the API into the list of available colors.
        /// </summary>
        private async Task GetColors()
        {
            await Task.Run(async () =>
                {
                    if (AvailableColors.IsEmpty())
                    {
                        var serverColors = await TerminalData.DataApi.ColorGet();
                        AvailableColors?.AddRange(serverColors?.Data ?? []);
                        AvailableColors?.Insert(0, new ColorModel() { Name = "Deep Teal", Value = AppColors.SecondaryGreen });
                    }
                }
            );

        }

        /// <summary>
        /// Fetches the current terminal information from the API.
        /// </summary>
        private async Task FetchCurrentTerminalInfo()
        {
            if (!IsNullOrWhiteSpace(TerminalData.DataApi.StoreUser.Terminal.TerminalId))
            {
                Terminal = TerminalData.DataApi.StoreUser.Terminal;
                return;
            }

            try
            {
                var responseWrapper = await TerminalData.DataApi.TerminalGet(new() { TerminalId = TerminalData.LocalTerminalConfig.TerminalId });

                if (responseWrapper.IsSuccess && responseWrapper.Data != null)
                {
                    Terminal = responseWrapper.Data;
                }
            }
            catch (Exception ex)
            {
                // Log any exceptions that occur during uniqueness check
                Console.WriteLine($"Error while fetching the terminal for home page: {ex.Message}");
            }
        }

        /// <summary>
        /// Fetches available dashboard layout configurations and updates UI.
        /// </summary>
        private async Task FetchAvailableDashboardLayoutConfigs()
        {
            var responseWrapper = await TerminalData.DataApi.ScreenLayoutSearchDetail<ScreenLayoutListModel>(new());
            var response = responseWrapper.Data ?? [];

            DashboardLayoutConfigs.Clear();
            DashboardLayoutConfigs.AddRange(response.Select(dashboardLayoutConfig => new DashboardLayoutDetail(dashboardLayoutConfig)));

            if (TerminalSpecificDashboardLayoutConfigs.Any())
            {
                string? recentDashboardLayoutId = null;
                if (AppStorageService != null)
                {
                    recentDashboardLayoutId = await AppStorageService.GetItemAsync<string>(AppConstants.SessionStorageKeys.DashboardLayoutId);
                }

                // Try to select the dashboard layout config that matches the most recently used layout ID from storage
                SelectedDashboardLayoutConfig = TerminalSpecificDashboardLayoutConfigs.FirstOrDefault(layoutConfig => layoutConfig.ScreenLayoutId == recentDashboardLayoutId);

                // If no recent layout is found, select the terminal's default screen layout or the first available layout
                if (SelectedDashboardLayoutConfig == null)
                {
                    SelectedDashboardLayoutConfig = TerminalSpecificDashboardLayoutConfigs.FirstOrDefault(layoutConfig => layoutConfig.ScreenLayoutId == Terminal.DefaultScreenLayoutId) ?? TerminalSpecificDashboardLayoutConfigs.FirstOrDefault();
                }

                CheckIfScannerWidgetTobeShownForMobile();                

                if (AppStorageService != null)
                {
                    await AppStorageService.SetItemAsync(AppConstants.SessionStorageKeys.DashboardLayoutId,
                        SelectedDashboardLayoutConfig?.ScreenLayoutId);
                }
            }

            CartDetailModel = GetItemListOrCartConfigsForMobileView((int)ScreenLayoutAddWidgetEnum.Cart);
            ItemListingDetailModel = GetItemListOrCartConfigsForMobileView((int)ScreenLayoutAddWidgetEnum.ItemList);
        }

        /// <summary>
        /// This method checks if the scanner button is to be shown for mobile layout.
        /// </summary>
        private void CheckIfScannerWidgetTobeShownForMobile()
        {
            try
            {
                var screenLayout = SelectedDashboardLayoutConfig?.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)ScreenLayoutDeviceTypeEnum.Mobile);
                if (screenLayout != null && screenLayout.DeviceTabScreenLayoutList.Any())
                {
                    IsScannerWidgetAvailableForMobile = screenLayout.DragModels.Any(x => x.Columns.Any(y => y.CellLayoutDetails?.WidgetId == (int)ScreenLayoutAddWidgetEnum.Scanner));
                }
            }
            catch(Exception ex)
            {
                Console.WriteLine($"Exception while fetching layout for mobile {ex.Message}");
            }
        }

        /// <summary>
        /// Toggles the cart open state for mobile and refreshes the cart list.
        /// </summary>
        private async Task OnClickToOpenCartInMobile()
        {
            IsCartOpenForMobile = !IsCartOpenForMobile;
            await GetCartList();
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Determines the screen layout type based on the breakpoint and fetches layouts.
        /// </summary>
        /// <param name="breakpoint">MudBlazor Breakpoint</param>
        private async Task ObtainScreenEnumBasedOnBreakPoint(Breakpoint breakpoint)
        {
            await JS.InvokeVoidAsync("getDivDimensions", DotNetObjectReference.Create(this));
            switch (breakpoint)
            {
                case Breakpoint.Xs:
                    CurrentEnumBasedOnScreen = ScreenLayoutDeviceTypeEnum.Mobile;
                    break;
                case Breakpoint.Sm:
                case Breakpoint.Md:
                    CurrentEnumBasedOnScreen = ScreenLayoutDeviceTypeEnum.Tablet;
                    break;
                case Breakpoint.Lg:
                case Breakpoint.Xl:
                case Breakpoint.Xxl:
                    CurrentEnumBasedOnScreen = ScreenLayoutDeviceTypeEnum.Web;
                    break;
            }
            AppConstants.ScreenSize = (int)CurrentEnumBasedOnScreen;

            //Added mobile scanner widget visibility check on breakpoint change
            if (breakpoint is Breakpoint.Xs)
            {
                CheckIfScannerWidgetTobeShownForMobile();
            }

            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Warm up the persistent payment iframe (no dialog) so the first open is instant.
        /// - Fetches fresh tokens via PreCheckout.
        /// - Builds the final plugin URL using hash params (#user & #config).
        /// - Initializes the persistent iframe overlay once (no reparent, no loaders).
        /// - Saves tokens to app storage and (optionally) JS cache for diagnostics.
        /// </summary>
        private async Task StartPaymentWarmupAsync()
        {
            try
            {
                // 1) Get warm tokens
                var resp = await TerminalData.DataApi.CartPreCheckout();
                if (!resp.IsSuccess || resp.Data == null)
                {
                    Console.WriteLine($"[Warmup] Skipped: PreCheckout failed: {resp.Error?.Message}");
                    return;
                }

                // 2) Build final URL (hash params per plugin spec)
                var baseUrl = resp.Data.PluginUrl ?? string.Empty;
                var userToken = resp.Data.UserToken ?? string.Empty;
                var cfgToken = resp.Data.PluginConfigToken ?? string.Empty;
                var fullUrl = $"{baseUrl}#user={userToken}&config={cfgToken}";

                // 3) Init the persistent overlay (creates the single shared iframe)
                await JS.InvokeVoidAsync("paymentOverlay.init", fullUrl);

                // 4) Persist for PaymentPlugin dialog to re-use instantly
                var tokenData = new CachedTokenData
                {
                    UserToken = userToken,
                    ConfigToken = cfgToken,
                    BasePluginUrl = baseUrl,
                    PluginUrl = fullUrl,
                    CacheTime = DateTime.UtcNow
                };

                if (AppStorageService != null)
                    await AppStorageService.SetItemAsync("CachedPaymentTokens", tokenData);

                // 5) Optional: JS-side cache (used only for debugging)
                try
                {
                    await JS.InvokeVoidAsync("cachePaymentTokens", new
                    {
                        userToken,
                        configToken = cfgToken,
                        basePluginUrl = baseUrl,
                        pluginUrl = fullUrl,
                        cacheTime = DateTime.UtcNow
                    });
                }
                catch { /* optional */ }

                Console.WriteLine("[Warmup] Overlay iframe initialized.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Warmup] Failed: {ex.Message}");
            }
        }


        /// <summary>
        /// Called after the component is rendered. Gets screen dimensions on first render.
        /// </summary>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await JS.InvokeVoidAsync("getDivDimensions", DotNetObjectReference.Create(this));
            }

            if (_cartComponent == null)
                return;

            if (PendingBarcodeStore.TryConsume(out var barcode))
            {
                await ScanItem(barcode!);
                await InvokeAsync(StateHasChanged);
            }
        }



        /// <summary>
        /// Retrieves the list of items in the cart from the API, updates the cart state,
        /// and recalculates the total price. Provides user feedback in case of errors.
        /// </summary>
        private async Task GetCartList()
        {
            try
            {
                SetLoading();
                var result = await TerminalData.DataApi.CartGet(true);
                if (result != null && result.IsSuccess && result.Data != null)
                {
                    UpdateMobileViewCartDetails(result.Data);

                }
                else
                {
                    UpdatePaymentButtonState(null);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching cart list: {ex.Message}");
            }
            finally
            {
                SetLoading(false);
                await InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// Retrieves the current drawer status from the data API and updates the <see cref="IAppState"/>.
        /// If an error occurs (other than NotFound), displays an error dialog with the message.
        /// Updates the drawer state based on the API response and notifies the UI to refresh.
        /// </summary>
        private async Task CheckDrawerStatus()
        {
            var response = await TerminalData.DataApi.DrawerGetCurrentOpen();

            //showing the dialog if error is other than not found
            if (response is { IsError: true, StatusCode: not HttpStatusCode.NotFound })
            {
                await ShowDialog(title: "Drawer Error",
                    contentText: response.Error?.Message ?? Empty,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
            }

            //Note: Taking the lastest drawer for the consideration.
            var drawer = response.Data?.LastOrDefault();
            DrawerService?.ApplyServerState(drawer, force: true);
        }

        /// <summary>
        /// Displays the dashboard based on the current state of the drawer.
        /// If the drawer is open and no dashboard layouts are loaded, it fetches the available layouts.
        /// If the drawer is closed, it opens the drawer dialog.
        /// </summary>
        private async Task ShowDashboardBasedOnDrawerStatus()
        {
            var isDrawerOpen = DrawerService?.IsOpen ?? false;
            if (isDrawerOpen)
            {
                if (DashboardLayoutConfigs.IsEmpty())
                {
                    await FetchCurrentTerminalInfo();
                    await FetchAvailableDashboardLayoutConfigs();
                }
            }
            else
            {
                if (TerminalData.DataApi.StoreUser.HasAllPermissions(Permission.DrawerOpen))
                {
                    OpenDrawerAsync();
                }
            }
        }

        /// <summary>
        /// Opens the drawer dialog and updates the drawer state based on the result.
        /// </summary>
        private void OpenDrawerAsync()
        {
            NavigateTo(Drawers.OpenDrawer, replace: true);
        }

        private void OnDrawerChanged(DrawerStateChangeArgs args)
        {
            if (args.Reason == DrawerStateChangeReason.SessionEnd)
                return;
            
            _ = ShowDashboardBasedOnDrawerStatus();
        }

        /// <summary>
        /// JSInvokable method to set calculated screen dimensions from JS interop.
        /// </summary>
        /// <param name="height">Screen height</param>
        /// <param name="width">Screen width</param>
        [JSInvokable]
        public async void SetCalculatedDimensions(int height, int width)
        {
            AppConstants.ScreenHeight = height - (IsHeaderVisible ? 110 : 80);
            AppConstants.ScreenWidth = width - 16;

            Console.WriteLine("Screen Layout height: " + AppConstants.ScreenHeight);
            Console.WriteLine("Screen Layout width: " + AppConstants.ScreenWidth);

            IsDimensionsCalculated = true;
        }

        /// <summary>
        /// This method accepts Column type instance containing the height, width 
        /// and other configuration details.
        /// 
        /// Over here, we are performing the calculations based on the available 
        /// screen size and figuring out the height and width of each sections
        /// which needs to be represented in the dashboard.
        /// 
        /// This method defines the style of the table data.
        /// </summary>
        private string GetTableDataStyle(Column cell)
        {
            var calculatedHeightAndWidth = GetCalculatedHeightAndWidth(cell.Height, cell.Width);
            var width = calculatedHeightAndWidth.Item2; // for extra width removal
            var height = calculatedHeightAndWidth.Item1;

            if (cell.CellLayoutDetails.WidgetId != 0)
            {
                return $"height: {height}px; width: {width}px; border-width: 1px; border-color:{AppColors.LighterGray}; background-color:{AppColors.White};";
            }
            return $"height: {height}px; width: {width}px; box-shadow: 0 2px 2px -1px rgba(0, 0, 0, 0.1); padding: 1px";
        }

        /// <summary>
        /// Returns the style string for a div inside a table cell.
        /// </summary>
        private string GetDivTableDataStyle(Column cell)
        {
            var size = GetCalculatedHeightAndWidth(cell.Height, cell.Width);
            return $"height: {size.Item1}px; width: {size.Item2 - 4}px; overflow: auto;";
        }

        /// <summary>
        /// Gets the height for a cell after adjustment.
        /// </summary>
        private double GetHeightForCell(Column cell)
        {
            var size = GetCalculatedHeightAndWidth(cell.Height, cell.Width);
            return size.Item1;
        }

        /// <summary>
        /// Gets the width for a cell after adjustment.
        /// </summary>
        private double GetWidthForCell(Column cell)
        {
            var size = GetCalculatedHeightAndWidth(cell.Height, cell.Width);
            return size.Item2;
        }

        /// <summary>
        /// Calculates the height and width for a cell based on screen size and layout.
        /// </summary>
        private Tuple<double, double> GetCalculatedHeightAndWidth(double height, double width)
        {
            var layout = GetConfigBasedOnCurrentTab();
            var totalHeight = layout.TotalViewPortHeight;
            var totalWidth = layout.TotalViewPortWidth;
            var calculatedHeight = ((AppConstants.ScreenHeight * height) / totalHeight);
            var calculatedWidth = ((AppConstants.ScreenWidth * width) / totalWidth);
            return Tuple.Create(calculatedHeight, calculatedWidth);
        }

        /// <summary>
        /// Returns the height and width for a widget cell, with additional adjustment.
        /// </summary>
        private Tuple<double, double> GetCellWidgetHeightAndWidth(double height, double width)
        {
            var baseSize = GetCalculatedHeightAndWidth(height, width);
            return Tuple.Create(baseSize.Item1, baseSize.Item2);
        }

        /// <summary>
        /// Gets the list of drag models for the current tab/screen type.
        /// </summary>
        private List<DragModel> GetConfigBaseDragModelOnCurrentTab()
        {
            var screenLayout = GetConfigBasedOnCurrentTab();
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
        /// Gets the screen layout details for item list or cart in mobile view.
        /// </summary>
        private ScreenLayoutDetailsModel GetItemListOrCartConfigsForMobileView(int matchingWidgetId)
        {
            ScreenLayoutDetailsModel? layoutDetails = null;
            List<DragModel> list = GetConfigBaseDragModelOnCurrentTab();
            foreach (var cell in list)
            {
                foreach (var col in cell.Columns)
                {
                    if (col.CellLayoutDetails.WidgetId == matchingWidgetId)
                    {
                        layoutDetails = col.CellLayoutDetails;
                    }
                }
            }
            return layoutDetails != null ? layoutDetails : new ScreenLayoutDetailsModel();
        }

        /// <summary>
        /// Gets the device type screen layout configuration for the current tab.
        /// </summary>
        private DeviceTypeScreenLayoutConfiguration GetConfigBasedOnCurrentTab()
        {
            if (SelectedDashboardLayoutConfig == null) return new();
            var screenLayout = SelectedDashboardLayoutConfig.LayoutData?.DeviceTypeScreenConfigList.FirstOrDefault(item => item.DeviceType == (int)CurrentEnumBasedOnScreen);
            return screenLayout ?? new();
        }

        /// <summary>
        /// Finds and returns the screen layout details based on a given identifier.
        /// </summary>
        private ScreenLayoutDetailsModel? FindScreenLayoutDetailByIdentifier(string identifier)
        {
            var position = GetPosition(identifier);
            return position == null
                ? null
                : GetConfigBaseDragModelOnCurrentTab()[position.x].Columns
                    .FirstOrDefault((item) => item.column == position.y)?.CellLayoutDetails;
        }

        /// <summary>
        /// Gets the section height for mobile view.
        /// </summary>
        private int GetMobileViewSectionHeight()
        {
            var height = (int)(AppConstants.ScreenHeight - (AppConstants.ScreenHeight / 15));
            return height;
        }

        /// <summary>
        /// Returns the position of the widget based on the identifier.
        /// </summary>
        private static Position? GetPosition(string identifier)
        {
            try
            {
                var positionArray = identifier.ToCharArray();
                return positionArray.Length == 2
                    ? new Position(int.Parse(positionArray[0].ToString()), int.Parse(positionArray[1].ToString()))
                    : null;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        /// <summary>
        /// Handles page navigation from the navigation component.
        /// </summary>
        private void OnClickOfPageNavigation(PageNavigation? pageNavigationData)
        {
            if (NavigationManager != null && pageNavigationData != null)
            {
                bool isPermissionAllowed = true;
                switch (pageNavigationData.NavigationPath)
                {
                    case $"{Routes.Item.Items}/add" : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.ItemCreate]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.BrandsLayout : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.BrandView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.ButtonLayouts.LayoutList : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.ButtonLayoutView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.CategoriesLayout : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.CategoryView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.ConfigureHeaderPage : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.HeaderEdit]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.ManageDashboardLayouts : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.DashboardView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.Discount : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.DiscountView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.Settings.Events : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.EventView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.Item.Items : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.ItemView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.LocationLayout : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.LocationView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.NotificationManagement : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.NotificationView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.Reports : 
                        //There are no permissions for the reports as of now.
                        break;
                    case Routes.Terminal.Terminals :
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.TerminalView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.Transaction.Transactions : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.TransactionView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.UnitsLayout : 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.UnitView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;
                    case Routes.NavRoutes.Users: 
                        if (!TerminalData.DataApi.StoreUser.HasAllPermissions([Permission.UserView]))
                        {
                            isPermissionAllowed = false;
                        }
                        break;

                }
                if (isPermissionAllowed)
                {
                    NavigationManager.NavigateTo(pageNavigationData.NavigationPath);
                }
                else
                {
                    ShowDialog(Strings.AccessDenied, Strings.NoPermissionToAccessPage);
                }
            }
        }

        /// <summary>
        /// Handles the switch layout button click and updates the selected layout.
        /// </summary>
        private async Task OnClickOfSwitchButton(DashboardLayoutDetail dashboardLayoutConfig)
        {
            try
            {
                SelectedDashboardLayoutConfig = dashboardLayoutConfig;
                await InvokeAsync(StateHasChanged);
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
            }
        }

        /// <summary>
        /// Returns an empty list. (Placeholder for future screen layout filtering.)
        /// </summary>
        private List<DragModel> GetSelectedScreenLayout()
        {
            return new List<DragModel>();
        }

        /// <summary>
        /// Generates a barcode image and updates the UI.
        /// </summary>
        private async void Generatebarcode()
        {
            var result = await BarcodeHelper.GenerateBarcode(GetValidBarcodeData());
            if (result.IsSuccess)
            {
                imageBase64 = result.Data;
                await InvokeAsync(StateHasChanged);
            }
            else
            {
                await DialogService.ShowMessageBox("Error", result.Message, "Ok");
            }
        }

        /// <summary>
        /// Returns a valid UPC-A barcode data string with checksum.
        /// </summary>
        private string GetValidBarcodeData()
        {
            var data = "12345678901";
            var checksum = Utilities.CalculateUPCAChecksum(data);
            return data + checksum;
        }

        /// <summary>
        /// Handles the barcode result event from the barcode helper.
        /// </summary>
        private async void BarcodeHelper_BarcodeResultHandler(object? sender, Common.Utility.Models.BarcodeResult e)
        {
            if (e.IsSuccess)
            {
                BarcodeText = e.Data ?? string.Empty;
                ScanItem(BarcodeText);
            }
            else
            {
                await ShowDialog(title: Strings.InvalidBarcode,
                    contentText: e.Message ?? Strings.UnknownError,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
            }
        }


        /// <summary>
        /// This method obtains the list of all categories.
        /// </summary>
        /// <returns>
        /// This method returns the list of category's
        /// </returns>
        private async Task GetCategoryList()
        {
            var response = await TerminalData.DataApi.CategorySearch(new CategorySearchRequest()
            {
                IncludeInactive = false,
                Limit = int.MaxValue,
                ReturnCount = true,
                Order = 1,
                Offset = 0
            });
            if (response.IsSuccess)
            {
                CategoryList = response.Data;
            }
        }

        /// <summary>
        /// This method obtains the list of Units from the API.
        /// </summary>
        ///
        /// <returns>
        /// A task representing the asynchronous operation.
        /// </returns>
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
        }

        private async Task ScanItem(string barcode)
        {

            var response = await TerminalData.DataApi.ItemSearchDetail(new ItemSearchRequest
            {
                SearchBy = barcode,
                SearchType = ItemSearchType.Barcode,
            });

            if (response.IsError || response.Data.IsNullOrEmpty())
            {
                await ShowItemNotFoundDialog(barcode);
                return;
            }

            var itemInfoModel = response.Data[0];

            if (itemInfoModel != null)
            {
                if (itemInfoModel.ItemAttributes.IsNullOrEmpty()) //this is single item
                {
                    itemInfoModel.Quantity = 1;
                    await AddorUpdateItem(itemInfoModel);
                }
                else
                {  //Item is variant
                    var variantItem = itemInfoModel.ItemAttributes.FirstOrDefault((item) => item.Barcode.Equals(barcode));
                    if (variantItem != null)
                    {
                        await AddorUpdateItem(new ItemModel()
                        {
                            Quantity = 1,
                            ItemId = variantItem.ItemId,
                            Price = Convert.ToDecimal(variantItem.Price),
                            Name = itemInfoModel.Name
                        });
                    }
                    else
                    {
                        await ShowItemNotFoundDialog(barcode);
                        return;
                    }
                }
            }
        }

        private async Task ShowAddItemDialog(string barcode)
        {
            var parameters = new DialogParameters<AddItemDialog>
            {
                {dialog => dialog.CategoryList, CategoryList},
                {dialog => dialog.Barcode, barcode },
                {dialog => dialog.UnitList, UnitList },
            };
            var options = new DialogOptions() { BackdropClick = false, CloseButton = false, NoHeader = true, MaxWidth = MaxWidth.ExtraExtraLarge, CloseOnEscapeKey = false, FullWidth = true, BackgroundClass = "my-custom-class" };
            var dialog = await DialogService.ShowAsync<AddItemDialog>(Empty, parameters, options);
            var result = await dialog.Result;
            if (result != null && !result.Canceled)
            {
                var returnedResult = await dialog.GetReturnValueAsync<ItemModel>();
                if (returnedResult != null)
                {
                    ShowMessage(Strings.ItemAddSuccess, Severity.Success, Icons.Material.Outlined.Check);
                    returnedResult.Quantity = 1;
                    await AddorUpdateItem(returnedResult);
                }
            }
        }


        /// <summary>
        /// Adds or updates an item in the cart. If the item already exists, its quantity is updated.
        /// Otherwise, the item is added to the cart. The cart is refreshed after the operation.
        /// </summary>
        /// <param name="item">The item to add or update in the cart.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task AddorUpdateItem(ItemModel item)
        {
            try
            {
                var existingItem = _cartComponent.CartItems.FirstOrDefault(x => x.CartItem.ItemId == item.ItemId);

                // Prepare the item to be added or updated
                var itemToBeAdded = new CartItemUpdate
                {
                    ItemId = item.ItemId,
                    Quantity = existingItem != null
                        ? existingItem.CartItem.Quantity + Convert.ToInt16(item.Quantity)
                        : Convert.ToInt16(item.Quantity)
                };

                await _cartComponent.AddorUpdateItem(new CartItemsUpdatesRequest()
                {
                        Items = new List<CartItemUpdate> { itemToBeAdded }
                });
                ShowMessage(Strings.ItemAddToCart, Severity.Success, Icons.Material.Outlined.Check);
            }
            catch (Exception ex)
            {
                // Log exception
                Console.WriteLine($"Exception while adding item to cart: {ex.Message}");
            }
            finally
            {
                //ShowLoader(false);
            }
        }

        private async void ShowDialog(string title, string message)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title },
                { dialog => dialog.PositiveBtnTxt, Strings.Ok },
                { dialog => dialog.ContentText, message},
                { dialog => dialog.VariantData, MudBlazor.Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
        }

        private async Task ShowItemNotFoundDialog(string barcode)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                 { dialog => dialog.ContentText, Strings.BarcodeNotRegistered },
                 { dialog => dialog.PositiveBtnTxt, Strings.AddItem },
                 { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                 { dialog => dialog.Color, Color.Error },
                 { dialog => dialog.IsShowNegativeButton, true},
                 { dialog => dialog.DialogTitle, Strings.NoMatch},
                 { dialog => dialog.VariantData, Variant.Text}
            };
            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());
            var result = await confirmationDialog.Result;
            if (result != null && !result.Canceled)
            {
                //TODO Show the dialog to insert the item and then again add the same item to the cart.
                //First we will check if category not exist then call all the categories and then show the item dialog popup.
                if (CategoryList.IsNullOrEmpty())
                {

                    await GetCategoryList();
                }
                if (UnitList.IsNullOrEmpty())
                {
                    await GetUnitsList();
                }
                await ShowAddItemDialog(barcode);
            }
            else
            {
                confirmationDialog.Close();
            }
        }

        /// <summary>
        /// Displays error messages to the user
        /// </summary>
        private void ShowMessage(string errorMessage, Severity serverity = Severity.Error, string Icon = Icons.Material.Outlined.Error)
        {
            // Implementation needed for showing messages to the user
            // Could use a MudBlazor Snackbar or other notification system
            if (IsNullOrEmpty(errorMessage) || Snackbar == null) return;

            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomCenter;
            Snackbar.Add(errorMessage, serverity, config =>
            {
                config.Icon = Icon;

            });
        }

        /// <summary>
        /// This method used for open pop up window.
        /// </summary>

        private void OnClickOfScanButton()
        {
            var policy = BarcodeScanPolicies.UpcAWithEan13Normalization().WithMessage(Strings.BarcodeFormatUnsupported);

            BarcodeHelper.OpenBarCodeScanner(
                showFilePicker: false,
                onScanOfBarcode: EventCallback.Factory.Create<string>(this, OnScanOfBarcode),
                policy: policy);
        }

        private async Task OnScanOfBarcode(string barcode)
        {
            /*if (IsBarCodeScanning) return;
            IsBarCodeScanning = true;*/
            //TOD Need to handle the to avoid multiple scanning of same barcode and move inside the ScanItem method.
            ScanItem(barcode);
        }

        /// <summary>
        /// Opens the widget configuration dialog for a given widget.
        /// </summary>
        private async Task OnItemWidgetConfiguration(string identifier, int widgetId)
        {
            //Retrieving widget data
            var widgetData = MockWidgetDataProvider
                .GetDummyDataForAddWidgetSideSheet(AvailableColors,Utilities.GetFontSize())
                .FirstOrDefault(item => item.Id == widgetId);

            widgetData.IsItemSelected = true;

            //Retrieving widget model
            var widgetModel = FindScreenLayoutDetailByIdentifier(identifier);

            var parameters = new DialogParameters<AddWidgetDialog>
            {
                { dialog => dialog.FromDashboard, true },
                { dialog => dialog.AddWidgetData, widgetData.CloneDeep() },
                { dialog => dialog.ScreenLayoutDetailsModelInfo, widgetModel.CloneDeep() },
                { dialog => dialog.DashboardLayoutIdWithDeviceType, DashboardLayoutIdWithDeviceType },
            };
            var options = GetCustomScreenLayoutDialog();
            var dialog = await DialogService.ShowAsync<AddWidgetDialog>(Empty, parameters, options);
            var result = await dialog.Result;
            if (result is { Data: not null, Canceled: false })
            {
                var screenLayoutDetailsModel = await dialog.GetReturnValueAsync<ScreenLayoutDetailsModel>() ?? new ScreenLayoutDetailsModel();
                UpdateWidgetConfigurations(screenLayoutDetailsModel.CloneDeep());
            }
        }

        /// <summary>
        /// Updates the widget configuration based on the provided screen layout details model.
        /// </summary>
        private void UpdateWidgetConfigurations(ScreenLayoutDetailsModel screenLayoutDetailsModel)
        {
            //retrieving the old screen layout widget model
            var oldScreenLayout = FindScreenLayoutDetailByIdentifier(screenLayoutDetailsModel.Identifier);
            oldScreenLayout?.Update(screenLayoutDetailsModel);
        }

        /// <summary>
        /// Returns dialog options for the widget configuration dialog.
        /// </summary>
        private static DialogOptions GetCustomScreenLayoutDialog()
        {
            return new DialogOptions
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
        /// Unregisters event handlers when the component is disposed.
        /// </summary>
        protected override void UnregisterEvents()
        {
            base.UnregisterEvents();
            BarcodeHelper.BarcodeResultHandler -= BarcodeHelper_BarcodeResultHandler;

            if (SwitchLayoutService != null)
            {
                SwitchLayoutService.OnSelectedLayoutChanged -= OnDashboardLayoutChanged;
            }

            if (DrawerService != null) 
                DrawerService.DrawerStateChanged -= OnDrawerChanged;
        }

        /// <summary>
        /// Refreshes the cart when an item is added.
        /// </summary>
        private async void RefreshCartOnItemAdded(CartModel data)
        {
            UpdateMobileViewCartDetails(data);
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Updates the payment button state based on the cart items.
        /// </summary>
        private void UpdatePaymentButtonState(List<CartItemModel> list)
        {
            if (list == null)
            {
                IsInValidCart = true;
                return;
            }
            IsInValidCart = !list.Any() || list.Any(item => item.AvailableQuantity.HasValue && item.Quantity > item.AvailableQuantity);
        }

        /// <summary>
        /// Click handler for "Make payment".
        /// Shows a short spinner only during preflight (CartCheckout + refresh message),
        /// then hides the spinner before the dialog appears.
        /// </summary>
        private async Task HandleMakePaymentClick()
        {
            if (_isOpeningPaymentDialog || _paymentDialogOpen) return;

            _isOpeningPaymentDialog = true;
            _isMakePaymentLoading = true;
            _ = InvokeAsync(StateHasChanged);
            await Task.Yield();

            bool preflightOk = false;
            try
            {
                preflightOk = await PreflightRefreshAsync(_carryOutMode == CarryOutMode.CarryOut); // CartCheckout + refresh postMessage
            }
            finally
            {
                _isMakePaymentLoading = false;
                _ = InvokeAsync(StateHasChanged);
            }
            try
            {
                await ShowPaymentPluginDialogAsync();
            }
            finally
            {
                _isOpeningPaymentDialog = false;
            }
        }

        /// <summary>
        /// Calls CartCheckout to get fresh tokens and posts the plugin refresh message.
        /// Also updates the local cache for next time.
        /// Returns true if we had tokens to post; false on error (non-fatal).
        /// </summary>
        private async Task<bool> PreflightRefreshAsync(bool carryOut)
        {
            string latestUser = string.Empty, latestConfig = string.Empty, latestBaseUrl = string.Empty;

            try
            {
                var resp = await TerminalData.DataApi.CartCheckout(new() { CarryOut = carryOut });
                if (resp.IsSuccess && resp.Data != null)
                {
                    latestUser = resp.Data.UserToken ?? string.Empty;
                    latestConfig = resp.Data.PluginConfigToken ?? string.Empty;
                    latestBaseUrl = resp.Data.PluginUrl ?? string.Empty;
                }
                else
                {
                    Console.WriteLine($"[Cart->Payment] CartCheckout failed: {resp.Error?.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Cart->Payment] CartCheckout exception: {ex.Message}");
            }

            if (string.IsNullOrWhiteSpace(latestUser) || string.IsNullOrWhiteSpace(latestConfig))
                return false;

            try
            {
                await JS.InvokeVoidAsync("paymentOverlay.refreshPaymentProcess", latestUser, latestConfig);
                Console.WriteLine("[Cart->Payment] refreshPaymentProcess posted");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Cart->Payment] postMessage failed: {ex.Message}");
            }

            try
            {
                if (SessionStorageService != null)
                {
                    var fullUrl = $"{latestBaseUrl}#user={latestUser}&config={latestConfig}";
                    await SessionStorageService.SetItemAsync("CachedPaymentTokens", new CachedTokenData
                    {
                        UserToken = latestUser,
                        ConfigToken = latestConfig,
                        PluginUrl = fullUrl,
                        BasePluginUrl = latestBaseUrl,
                        CacheTime = DateTime.UtcNow
                    });
                }
            }
            catch { /* non-fatal */ }

            return true;
        }

        /// <summary>
        /// Opens the PaymentPlugin dialog and waits for result.
        /// </summary>
        private async Task<bool> ShowPaymentPluginDialogAsync()
        {
            if (_paymentDialogOpen) return false;
            _paymentDialogOpen = true;

            try
            {
                var parameters = new DialogParameters<PaymentPlugin>
        {
            { d => d.RefreshCallBack, EventCallback.Factory.Create(this, HandleCartRefresh) }
        };

                var options = new DialogOptions
                {
                    BackdropClick = false,
                    NoHeader = true,
                    CloseButton = false,
                    MaxWidth = MaxWidth.Small,
                    CloseOnEscapeKey = false,
                    FullWidth = true,
                    BackgroundClass = "background-blur-class"
                };

                var dlg = await DialogService.ShowAsync<PaymentPlugin>(title: null, parameters, options);
                var result = await dlg.Result;
                return result != null && !result.Canceled;
            }
            finally
            {
                _paymentDialogOpen = false;
            }
        }

        /// <summary>
        /// Handles cart refresh callback from the payment plugin.
        /// </summary>
        public void HandleCartRefresh()
        {
            GetCartList().ForgetOrThrow();
        }
        private void ShowLoader(bool val)
        {
            InvokeAsync(() =>
            {
                SetLoading(val);
            });

        }

        public async void UpdateMobileViewCartDetails(CartModel data)
        {
            TotalItems = data?.Items.Count ?? 0;
            TotalQuantity = data?.Items.Sum(item => item.Quantity) ?? 0;
            TotalAmount = data?.Items?.Sum(item => Convert.ToDouble(item.Price) * item.Quantity) ?? 0;
            UpdatePaymentButtonState(data?.Items);

            await InvokeAsync(StateHasChanged);
        }

        private async Task PrintTransactionReceipt(TransactionModel transactionModel)
        {
            await ShowManagePrinterDialog(transactionModel.TransactionId);
        }

        private void OnEatIn()
        {
            _carryOutMode = CarryOutMode.EatIn;
            _ = HandleMakePaymentClick();
        }

        private void OnCarryOut()
        {
            _carryOutMode = CarryOutMode.CarryOut;
            _ = HandleMakePaymentClick();
        }
    }
}
