using Common.Utility.Extensions;
using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Screen;
using StoresUI.Shared.Resources;
using StoresUI.Shared.Utils;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using Color = MudBlazor.Color;

namespace StoreUI.Pages.Pages.ButtonLayoutFeature
{
    public partial class ButtonListingLayout : AuthPageBase
    {
        [Inject] IDialogService DialogService { get; set; }
        [Inject] IJSRuntime JSRuntime { get; set; }

        public List<ButtonLayoutDetailModel> ButtonLayoutConfigs { get; set; } = new();

        [Parameter, SupplyParameterFromQuery(Name = "buttonLayout")]
        public string ButtonLayout { get; set; }

        public bool IsListingVisible = true;
        
        private int CurrentPage = 1;
        private int RowsPerPage = 10;
        private int NumberOfPages;
        private string SearchText = string.Empty;
        //This is for to manage the loaders to avoid while showing the search.
        private bool IsShowLoader = true;
        
        // Task completion sources to manage initialization sequencing
        private readonly TaskCompletionSource<bool> _authReadyTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _layoutReadyTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool _initialized;

        // Cancellation and sequencing to prevent stale updates
        private CancellationTokenSource _loadCts;
        private int _loadSeq;

        private ScreenLayoutDeviceTypeEnum? _activeScreenLayout;
        public ScreenLayoutDeviceTypeEnum? ActiveScreenLayout
        {
            get => _activeScreenLayout;
            set
            {
                var isSwitchingBetweenMobileAndDesktop = (_activeScreenLayout == ScreenLayoutDeviceTypeEnum.Mobile && (value == ScreenLayoutDeviceTypeEnum.Tablet || value == ScreenLayoutDeviceTypeEnum.Web)) ||
                ((_activeScreenLayout == ScreenLayoutDeviceTypeEnum.Tablet || _activeScreenLayout == ScreenLayoutDeviceTypeEnum.Web) && value == ScreenLayoutDeviceTypeEnum.Mobile);
                _activeScreenLayout = value;

                if (isSwitchingBetweenMobileAndDesktop)
                {
                    // Clear both list once user resizes the window
                    CurrentPage = 1;
                    MobileCurrentPage = 1;
                    MobileAllLoaded = false;
                    ButtonLayoutConfigs.Clear();
                    MobileButtonLayoutConfigs.Clear();
                    FetchButtonConfigurationsBasedOnScreenSize();
                }
            }
        }


        private bool HasCreateButtonLayoutPermission { get; set; }
        private bool HasDeleteButtonLayoutPermission { get; set; }
        private bool HasEditButtonLayoutPermission { get; set; }
        private bool HasViewButtonLayoutPermission { get; set; }

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            await base.OnAuthenticatedInitializedAsync();
            
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.ManageDashboard;   
            }
            GetPermissions();
            _authReadyTcs.TrySetResult(true);
            _ = InitializeOnceAsync();
        }

        /// <summary>
        /// Ensures that initialization logic is executed only after authentication and layout are ready.
        /// Waits for both authentication and layout readiness, then loads button configurations based on screen size.
        /// </summary>
        private async Task InitializeOnceAsync()
        {
            if (_initialized)
                return;

            // Wait for both authentication and the first breakpoint
            await Task.WhenAll(_authReadyTcs.Task, _layoutReadyTcs.Task);

            if (_initialized)
                return;

            _initialized = true;

            
            // Perform the initial load based on the determined screen size
            FetchButtonConfigurationsBasedOnScreenSize();
        }

        private void GetPermissions()
        {
            //Currently using Permission directly, Can change to Permission utitlity in future
            var user = TerminalData.DataApi.StoreUser;
            HasCreateButtonLayoutPermission = user.HasAllPermissions(Permission.ButtonLayoutCreate);
            HasDeleteButtonLayoutPermission = user.HasAllPermissions(Permission. ButtonLayoutDelete);
            HasEditButtonLayoutPermission = user.HasAllPermissions(Permission.ButtonLayoutEdit);
            HasViewButtonLayoutPermission = user.HasAllPermissions(Permission.ButtonLayoutView);
            StateHasChanged();
        }

        public async Task OnDeleteOfButtonLayoutItem(ButtonLayoutDetailModel buttonLayoutDetailModel)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.ContentText, Strings.DeleteButtonLayoutConfirmationTxt },
                { dialog => dialog.PositiveBtnTxt, Strings.Delete },
                { dialog => dialog.NegativeBtnTxt, Strings.Cancel},
                { dialog => dialog.Color, Color.Error },
                { dialog => dialog.IsShowNegativeButton, true},
                { dialog => dialog.DialogTitle, Strings.DeleteButtonLayoutDialogTitle},
                { dialog => dialog.VariantData, Variant.Text}
            };

            var confirmationDialog = await DialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            if (result is { Canceled: false })
            {
                SetLoading();
                var responseWrapper = await TerminalData.DataApi.ButtonLayoutDelete(
                    new ButtonLayoutIdRequest { ButtonLayoutId = buttonLayoutDetailModel.ButtonLayoutId }
                );
                var serverMessage = responseWrapper.Data;

                if (responseWrapper.IsSuccess && ButtonLayoutConfigs.Remove(buttonLayoutDetailModel))
                {
                    if(!ButtonLayoutConfigs.Any() && CurrentPage > 1)
                    {
                        CurrentPage--;
                    }
                    if (IsMobileView())
                    {
                        MobileCurrentPage = 1;
                        MobileButtonLayoutConfigs.Clear();
                        await LoadMobileButtonLayoutsAsync();
                    }
                    else
                    {
                        await FetchButtonConfigurationListing(CurrentPage);
                    }
                    SetLoading(false);
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        private async Task OnSearchTextChanged(string searchText)
        {
            try {
                IsShowLoader = false;
                SearchText = searchText;
                if (IsMobileView()) {
                     MobileCurrentPage = 1;
                     MobileButtonLayoutConfigs.Clear();
                     await InvokeAsync(StateHasChanged);
                     await LoadMobileButtonLayoutsAsync();
                } else { 
                    CurrentPage = 1;
                    await  FetchButtonConfigurationListing(CurrentPage, true);
                }
            }
            catch(Exception e){ }
            finally
            {
                IsShowLoader = true;
                await InvokeAsync(StateHasChanged);
            }
        }

        public void OnClickOfViewCategoryChange()
        {
            IsListingVisible = !IsListingVisible;
        }

        public async void OnBackClick()
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }

        /// <summary>
        /// This will navigate to Add or Edit or View Page based on action and selected button layout
        /// action can be add, edit or view
        /// in case of view or edit detailModel should not be null
        /// </summary>
        /// <param name="action"></param>
        /// <param name="detailModel"></param>
        public void NavigateToAddOrEditOrView(string action,ButtonLayoutDetailModel detailModel = null)
        {
            if(action.ToLower() == "add")
            {
                NavigationManager?.NavigateTo(Routes.ButtonLayouts.LayoutList + "/add");
                return;
            }
            var path = Routes.ButtonLayouts.LayoutList + $"/{detailModel.ButtonLayoutId}";
            if(action.ToLower() == "edit")
            {
                path += $"/{action}";
            }
            NavigationManager?.NavigateTo(path);
        }

        public bool GetIsShowLoader()
        {
            return !IsShowLoader;
        }

        private async Task<List<ButtonLayoutDetailModel>> FetchButtonConfigurationListing(int page, bool isFromSearch = false)
        {
            if (!IsMobileView() && !isFromSearch)
            {
                SetLoading();
            }

            page = Math.Max(0, (page - 1) * RowsPerPage);
            ButtonLayoutSearchRequest request = new ButtonLayoutSearchRequest()
            {
                Limit = RowsPerPage,
                Offset = page,
                Order = 1,
                ReturnCount = true,
                SearchBy = SearchText,
            };
            var responseWrapper = await TerminalData.DataApi.ButtonLayoutSearchDetail<ButtonLayoutConfigModel>(request);
            var response = responseWrapper.Data ?? [];

            NumberOfPages = Math.Max(1, (int)Math.Ceiling((double)(responseWrapper.TotalCount ?? 0) / RowsPerPage));

            ButtonLayoutConfigs.Clear();

            ButtonLayoutConfigs.AddRange(response.Select(buttonLayoutDetailConfig => buttonLayoutDetailConfig.ToButtonLayoutDetailModel()));

            if (!IsMobileView() && !isFromSearch)
            {
                Console.WriteLine("ButtonListing:: FetchButtonConfigurationListing :: SetLoading False");
                SetLoading(false);
            }

            return ButtonLayoutConfigs;
        }

        private async void PageChanged(int i)
        {
            try
            {
                SetLoading();
                CurrentPage = i;
                await FetchButtonConfigurationListing(CurrentPage);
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
        private string GetWidth()
        {
            if(AppConstants.ScreenSize == (int)ScreenLayoutDeviceTypeEnum.Web)
            {
                return $"{(AppConstants.ScreenWidth / 2) - 50}px";
            }
            else
            {
               return $"{(AppConstants.ScreenWidth) - 80}px";
            }
        }
        private void VoidCallback(ButtonClickContext buttonConfigModel)
        {
            // Nothing to Do here are as these screen is for view only
        }
        private int GetWidthForGridItem(int columns)
        {
            if(AppConstants.ScreenSize == (int)ScreenLayoutDeviceTypeEnum.Web)
            {
               var availableWidth =  (AppConstants.ScreenWidth / 2) - 70 - (5 * (columns - 1));
                return (int)(availableWidth / columns);
            }
            else 
            {
              var availableWidth =  AppConstants.ScreenWidth - 80 - (5 * (columns - 1));
                return (int)(availableWidth / columns);
            } 
        }
        private int GetHeightForGridItem(int rows)
        {
            var availableWidth = 500 - 10 - ( 5 * rows-1);
            return (int)(availableWidth / rows);
        }
        private ButtonConfigModel GetButtonItem(List<ButtonConfigModel> buttons, int row, int column)
        {
            var item = buttons.FirstOrDefault(x=>x.Id == $"{row}{column}");
            return item;
        }
        private int GetPadding()
        {
            return AppConstants.ScreenSize == (int)ScreenLayoutDeviceTypeEnum.Web ? 10 : 0;
        }

        private string GetTableStyle(ButtonLayoutScreenConfigModel screenlayout)
        {
            return $"display: grid; grid-template-columns: repeat({screenlayout.Columns}, {GetWidthForGridItem(screenlayout.Columns)}px); grid-template-rows: repeat({screenlayout.Rows}, {GetHeightForGridItem(screenlayout.Rows)}px); gap: 5px; height:{500}px; width: {GetWidth()};padding:{GetPadding()}px";
        }

        private async Task ObtainScreenEnumBasedOnBreakPoint(Breakpoint breakpoint)
        {
            await JS.InvokeVoidAsync("getDivDimensions", DotNetObjectReference.Create(this));

            switch (breakpoint)
            {
                case Breakpoint.Xs:
                    ActiveScreenLayout = ScreenLayoutDeviceTypeEnum.Mobile;
                    AppConstants.ScreenSize = (int)ScreenLayoutDeviceTypeEnum.Mobile;
                    break;
                case Breakpoint.Sm:
                case Breakpoint.Md:
                    ActiveScreenLayout = ScreenLayoutDeviceTypeEnum.Tablet;
                    AppConstants.ScreenSize = (int)ScreenLayoutDeviceTypeEnum.Tablet;
                    break;
                
                case Breakpoint.Lg:
                case Breakpoint.Xl:
                case Breakpoint.Xxl:
                    ActiveScreenLayout = ScreenLayoutDeviceTypeEnum.Web;
                    AppConstants.ScreenSize = (int)ScreenLayoutDeviceTypeEnum.Web;
                    break;
            }
            
            // Release the layout barrier and try one-time init
            _layoutReadyTcs.TrySetResult(true);
            if (!_initialized)
                _ = InitializeOnceAsync();
            
            await InvokeAsync(StateHasChanged);
        }

        private void FetchButtonConfigurationsBasedOnScreenSize()
        {
            // Start loading the appropriate data based on the screen size
            if (IsMobileView())
            {
                _ = LoadMobileButtonLayoutsAsync();
            }
            else
            {
                _ =  FetchButtonConfigurationListing(0);
            }
        }

        [JSInvokable]
        public void SetCalculatedDimensions(int height, int width)
        {
            AppConstants.ScreenHeight = height - 4;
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
        #region Mobile Pagination Code
        /// <summary>
        /// Region containing logic and state for mobile infinite scrolling pagination.
        /// This includes:
        /// - Element reference for the scrollable div used in mobile view.
        /// - State fields for current page, loading status, and completion detection.
        /// - The list of loaded button layout configurations for mobile.
        /// - Methods for initialization, scroll event handling, and data loading.
        /// - Helper method to determine if the current view is mobile.
        /// - Internal class for DOM element scroll dimension representation.
        /// </summary>
        /// <summary>
        /// Reference to the scrollable div element used for mobile infinite scrolling.
        /// </summary>
        private ElementReference mobileScrollDiv;
        /// <summary>
        /// The current page number for mobile pagination.
        /// </summary>
        private int MobileCurrentPage = 1;
        /// <summary>
        /// Indicates whether mobile data is currently being loaded.
        /// </summary>
        private bool IsMobileLoading = false;
        /// <summary>
        /// Indicates whether all mobile data has been loaded (no more pages).
        /// </summary>
        private bool MobileAllLoaded = false;
        /// <summary>
        /// The list of button layout configurations loaded for mobile view.
        /// </summary>
        private List<ButtonLayoutDetailModel> MobileButtonLayoutConfigs = new();

        /// <summary>
        /// Handles the scroll event for the mobile list. Loads more items if the user scrolls near the bottom.
        /// </summary>
        private async Task OnMobileScroll()
        {
            if (IsMobileLoading || MobileAllLoaded)
                return;

            var div = await JS.InvokeAsync<DomRect>("eval", $"(function(){{var d=document.getElementById('{mobileScrollDiv.Id}');return d?{{scrollTop:d.scrollTop,scrollHeight:d.scrollHeight,clientHeight:d.clientHeight}}:{{}};}})()");
            if (div != null && div.scrollTop + div.clientHeight >= div.scrollHeight - 50)
            {
                await LoadMobileButtonLayoutsAsync();
            }
        }

        /// <summary>
        /// Loads the next page of button layouts for mobile view and updates the state.
        /// </summary>
        private async Task LoadMobileButtonLayoutsAsync()
        {
            if (MobileCurrentPage == 1)
            {
                SetLoading();
            }
            else
            {
                IsMobileLoading = true;
            }
            _ = InvokeAsync(StateHasChanged);

            // Simulate data fetch, replace with your actual data source and paging logic
            var items = await FetchButtonLayoutsPageAsync(MobileCurrentPage);
            if (items.Count < RowsPerPage)
            {
                MobileAllLoaded = true;
            }
            
            MobileButtonLayoutConfigs.AddRange(items);
            if (MobileCurrentPage == 1)
            {
                SetLoading(false);
            }
            else
            {
                IsMobileLoading = false;
            }
            MobileCurrentPage++;
            _ = InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Fetches a page of button layout detail models for mobile view.
        /// Replace this with your actual data fetching logic.
        /// </summary>
        /// <param name="page">The page number to fetch.</param>
        /// <param name="pageSize">The number of items per page.</param>
        /// <returns>A list of <see cref="ButtonLayoutDetailModel"/> for the requested page.</returns>
        private Task<List<ButtonLayoutDetailModel>> FetchButtonLayoutsPageAsync(int page)
        {
            return FetchButtonConfigurationListing(page);
        }

        /// <summary>
        /// Determines if the current view is a mobile view based on screen size.
        /// </summary>
        /// <returns>True if the view is mobile; otherwise, false.</returns>
        private bool IsMobileView()
        {
            // Implement logic to detect mobile view if needed
            return ActiveScreenLayout == ScreenLayoutDeviceTypeEnum.Mobile;
        }

        /// <summary>
        /// Represents the dimensions of a DOM element used for scroll calculations.
        /// </summary>
        private class DomRect
        {
            /// <summary>
            /// The number of pixels that the content of an element is scrolled vertically.
            /// </summary>
            public double scrollTop { get; set; }
            /// <summary>
            /// The entire height of an element in pixels, including content not visible on the screen due to overflow.
            /// </summary>
            public double scrollHeight { get; set; }
            /// <summary>
            /// The inner height of an element in pixels, including padding but not the horizontal scrollbar height, border, or margin.
            /// </summary>
            public double clientHeight { get; set; }
        }
        #endregion
    }
}
