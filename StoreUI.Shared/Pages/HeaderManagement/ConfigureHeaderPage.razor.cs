using Common.Utility.Models;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Code;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using StoreUI.Pages.Pages.CommonComponents;
using StoreUI.Pages.Services;

namespace StoreUI.Pages.Pages.HeaderManagement
{
    public partial class ConfigureHeader: AuthPageBase
    {
        /// <summary>
        /// Opens the hardware drawer.
        /// </summary>
        private void OpenDrawerHardware() => DrawerService?.OpenCashDrawerHardware();

        /// <summary>
        /// Gets a value indicating whether the cash drawer is currently connected and available for use.
        /// </summary>
        public bool IsCashDrawerConnected => DrawerService?.IsCashDrawerConnected == true;

        private bool _offlineOnlineStatusVisible;
        public bool OnlineOfflineStatusVisible
        {
            get
            {
                return _offlineOnlineStatusVisible;
            }
            set
            {
                _offlineOnlineStatusVisible = value;
                if (OnlineOfflineStatusVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);
            }
        }

        private bool _syncButtonVisible;
        public bool SyncButtonVisible
        {
            get
            {
                return _syncButtonVisible;
            }
            set
            {
                _syncButtonVisible = value;
                if (SyncButtonVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }

        private bool _dateAndTimeVisible;
        public bool DateAndTimeVisible
        {
            get
            {
                return _dateAndTimeVisible;
            }
            set
            {
                _dateAndTimeVisible = value;
                if (DateAndTimeVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }

        /* Removed the TenantTerminalInfo CheckBox  so here setting it true*/

        private bool _tenantTerminalInfoVisible = true;
        public bool TenantTerminalInfoVisible
        {
            get
            {
                return _tenantTerminalInfoVisible;
            }
            set
            {
                _tenantTerminalInfoVisible = true;
              /*  if (TenantTerminalInfoVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }*/
                InvokeAsync(StateHasChanged);

            }
        }
        private bool _salePeriodVisible;
        public bool SalePeriodVisible
        {
            get
            {
                return _salePeriodVisible;
            }
            set
            {
                _salePeriodVisible = value;
                if (SalePeriodVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }
        private bool _switchLayoutButtonVisible;
        public bool SwitchLayoutButtonVisible
        {
            get
            {
                return _switchLayoutButtonVisible;
            }
            set
            {
                _switchLayoutButtonVisible = value;
                if (SwitchLayoutButtonVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }
        private bool _isConfigureHeaderBarVisible;
        public bool IsConfigureHeaderBarVisible
        {
            get
            {
                return _isConfigureHeaderBarVisible;
            }
            set
            {
                _isConfigureHeaderBarVisible = value;
                SetStyleForConfigureBar();
                InvokeAsync(StateHasChanged);

            }
        }
        private bool _managePrinterVisible;
        public bool PrinterSettingsVisible
        {
            get
            {
                return _managePrinterVisible;
            }
            set
            {
                _managePrinterVisible = value;
                if (PrinterSettingsVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }

        private bool _drawerVisible;
        public bool DrawerVisible
        {
            get
            {
                return _drawerVisible;
            }
            set
            {
                _drawerVisible = value;
                if (DrawerVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }

        private bool _scannerVisible;
        public bool ScannerVisible
        {
            get
            {
                return _scannerVisible;
            }
            set
            {
                _scannerVisible = value;
                if (ScannerVisible)
                {
                    IsConfigureHeaderBarVisible = true;
                }
                InvokeAsync(StateHasChanged);

            }
        }

        private string? _headerBarStyle;
        private string? HeaderBarStyle
        {
            get
            {
                return _headerBarStyle;
            }
            set
            {
                _headerBarStyle = value;
                InvokeAsync(StateHasChanged);
            }
        }

        private async void SetStyleForConfigureBar()
        {
            HeaderBarStyle = IsConfigureHeaderBarVisible ?
                    IsHeaderVisible ? "margin-top:-50px;padding:0px;height:50px;background-color:#515153; width:100%;place-content:center;gap:20px;display:flex;align-items:center;position:relative;"
                   : "margin-top:0px;padding:0px;height:50px;background-color:#515153; width:100%;place-content:center;gap:20px;display:flex;align-items:center;position:relative;"
                  : "margin-top:-50px;padding:0px;height:50px;background-color:#515153; width:100%;place-content:center;gap:20px;display:flex;align-items:center;position:relative;";
            await InvokeAsync(StateHasChanged);
        }

        public bool IsConnected { get; set; } = TerminalData.StoreDataStatus.Online;

        private string currentTime = DateTime.Now.ToString("MM/dd/yyyy hh:mm tt");

        [Inject] ISnackbar? Snackbar { get; set; }

        [Inject] public IAppStorageService? SessionStorageService { get; set; }
        [Inject] public SharedHeaderStateService? SharedHeaderStateService { get; set; }
        private HeaderConfigurationModel? LastConfiguration { get; set; }
        private string SalePeriodTime = "";

        //Using static values for now
        private string EventName = "Event Name";
        private string DailyHoursString = "12:00AM - 12:00PM";
        private string EventDurationString = "01/12/25 12:00AM - 01/12/25 12:00PM";

        public Origin TransformOrigin { get; set; } = Origin.TopCenter;
        public Origin AnchorOrigin { get; set; } = Origin.BottomCenter;

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            await base.OnAuthenticatedInitializedAsync();
            
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.ConfigureHeader;
            }
            UpdateHeaderValues();
            IsConnected = TerminalData.StoreDataStatus.Online;
            await GetSalePeriodTimeString();
            RegisterEvent();
        }


        /// <summary>
        /// This will return the current tenant time in the format "MM/dd/yyyy hh:mm tt".
        /// </summary>
        /// <returns></returns>
        private string GetCurrentTime()
        {
            var dateTimeLocal = TimeUtcUserToday();
            var dateTimeTenant = TerminalData.DataApi.StoreUser.TimeUtcToUser(dateTimeLocal);
            return dateTimeTenant.ToString("MM/dd/yyyy hh:mm tt");
        }

        // Summary:
        //     Returns a datetime in UTC that is the start of the day in the user's timezone.
        public DateTime TimeUtcUserToday()
        {
            DateTime dateTime = TerminalData.DataApi.StoreUser.TimeUtcToUser(DateTime.UtcNow);
            DateTime value = new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, dateTime.Second, dateTime.Millisecond, DateTimeKind.Unspecified);
            return TerminalData.DataApi.StoreUser.TimeUserToUtc(value);
        }

        private async void UpdateHeaderValues()
        {
            LastConfiguration = SharedHeaderStateService?.HeaderConfigurationData;
            if (LastConfiguration != null)
            {
                DateAndTimeVisible = LastConfiguration.IsDateTimeVisible;
                SyncButtonVisible = LastConfiguration.IsSyncButtonVisible;
                SalePeriodVisible = LastConfiguration.IsSalePeriodVisible;
                PrinterSettingsVisible = LastConfiguration.IsPrinterSettingsVisible;
                SwitchLayoutButtonVisible = LastConfiguration.IsSwitchLayoutButtonVisible;
                DrawerVisible = LastConfiguration.IsPhysicalDrawerIconVisible;
                ScannerVisible = LastConfiguration.IsScannerIconVisible;
                OnlineOfflineStatusVisible = LastConfiguration.IsOnlineOfflineStatusVisible;
                //  TenantTerminalInfoVisible = LastConfiguration.IsTenantAndTerminalInfoVisible;
                TenantTerminalInfoVisible = true;
                if (!OnlineOfflineStatusVisible && !SyncButtonVisible && !SwitchLayoutButtonVisible && !ScannerVisible && !DrawerVisible && !DateAndTimeVisible && !SalePeriodVisible)
                {
                    IsConfigureHeaderBarVisible = false;
                }
            }
            else
            {
                OnlineOfflineStatusVisible = SyncButtonVisible = SalePeriodVisible = SwitchLayoutButtonVisible  = DateAndTimeVisible = ScannerVisible =DrawerVisible = true;
                IsConfigureHeaderBarVisible = true;
            }
            await InvokeAsync(StateHasChanged);
        }

        private async Task GetSalePeriodTimeString()
        {
            Console.WriteLine("Drawer :: Current Open Drawer :: HeaderConfiguration");
            var result = await TerminalData.DataApi.DrawerGetCurrentOpen();
            if(result.IsSuccess && result.Data!=null &&  result.Data.Any())
            {
                var DrawerOpenDate = result.Data.First().DrawerDate.ToString("MM/dd/yyyy");
                var DrawerCloseDate = "";
                SalePeriodTime = $"{DrawerOpenDate} - {DrawerCloseDate}";
            }
            else
            {
                SalePeriodTime = $"";
            }
            await InvokeAsync(StateHasChanged);
        }

        private async Task SaveButtonClicked()
        {
            try
            {
                var config = new HeaderConfig()
                {
                    HeaderConfiguraitonData = new Dictionary<string, bool>()
                    {
                        { "IsHeaderConfigSaved", true },
                        { "IsDateTimeChecked", DateAndTimeVisible },
                        { "IsOnlineOfflineStatusVisible", OnlineOfflineStatusVisible },
                        { "IsSalePeriodVisible", SalePeriodVisible },
                        { "IsSwitchLayoutButtonVisible", SwitchLayoutButtonVisible },
                        { "IsPhysicalDrawerIconVisible", DrawerVisible },
                        { "IsScannerIconVisible", ScannerVisible },
                        { "IsPrinterSettingsVisible", PrinterSettingsVisible }
                        //{"IsSyncButtonVisible",SyncButtonVisible },
                       // {"IsTenantAndTerminalInfoVisible",TenantTerminalInfoVisible }
                    }
                };
                SetLoading();
                var response = await TerminalData.DataApi.TerminalConfigSave<HeaderConfig>(config, "HeaderConfig");
                if (response.IsSuccess)
                {
                    LastConfiguration = new HeaderConfigurationModel
                    {
                        IsDateTimeVisible = DateAndTimeVisible,
                        IsSalePeriodVisible = SalePeriodVisible,
                        IsPrinterSettingsVisible = PrinterSettingsVisible,
                        IsSwitchLayoutButtonVisible = SwitchLayoutButtonVisible,
                        IsOnlineOfflineStatusVisible = OnlineOfflineStatusVisible,
                        IsPhysicalDrawerIconVisible = DrawerVisible,
                        IsScannerIconVisible = ScannerVisible,
                        //IsSyncButtonVisible = SyncButtonVisible,
                        //IsTenantAndTerminalInfoVisible = TenantTerminalInfoVisible,
                    };
                    
                    Console.WriteLine("Drawer :: update header :: HeaderConfiguration");
                    SharedHeaderStateService?.UpdateHeader(LastConfiguration);
                    await UpdateBarVisibility();
                    ShowSnackBar(Strings.HeaderSavedSuccessfully,true);
                }
                else
                {
                    ShowSnackBar(response.Error.Message,false);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception:- {ex.Message}  --->  Exception Oucccred at:- {ex.StackTrace}");
            }
            finally
            {
                SetLoading(false);
            }
        }

        private async Task UpdateBarVisibility()
        {
            if (!DateAndTimeVisible && !OnlineOfflineStatusVisible && !SalePeriodVisible && !SwitchLayoutButtonVisible && !DrawerVisible &&!ScannerVisible && !SyncButtonVisible)
            {
                IsConfigureHeaderBarVisible = false;
                /*if (MainLayout!=null)
                    MainLayout.IsHeaderVisible = false;*/
                
            }
            else
            {
                IsConfigureHeaderBarVisible = true;
                /*if (MainLayout != null)
                    MainLayout.IsHeaderVisible = true;*/
            }
            SetStyleForConfigureBar();
            await InvokeAsync(StateHasChanged);
        }

        private void ShowSnackBar(string message,bool success)
        {
            if (Snackbar == null)
                return;
            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.BottomLeft;
            Snackbar.Add(message, success ? Severity.Success : Severity.Warning, config =>
            {
                config.Icon = Icons.Material.Outlined.Check;
            });
        }

        private async void CancelButtonClicked()
        {
            await ShowCancelBtnDialog();
        }

        private async Task ShowCancelBtnDialog()
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            { 
                { dialog => dialog.VariantData, Variant.Text },
                { dialog => dialog.IsShowNegativeButton, true },
                { dialog => dialog.NegativeBtnTxt, Strings.DiscardChanges },
                { dialog => dialog.DialogTitle, Strings.ChangesNotSavedTitle },
                { dialog => dialog.PositiveBtnTxt, Strings.KeepEditing },
                { dialog => dialog.ContentText, Strings.ChangesNotSavedMsg },
            };

            var confirmationDialog = await DialogService!.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());


            var result = await confirmationDialog.Result;

            if (result is { Canceled: false })
            {
              
            }
            else
            {
                OnlineOfflineStatusVisible = LastConfiguration.IsOnlineOfflineStatusVisible;
                //SyncButtonVisible = LastConfiguration.IsSyncButtonVisible;
                SwitchLayoutButtonVisible = LastConfiguration.IsSwitchLayoutButtonVisible;
                DrawerVisible = LastConfiguration.IsPhysicalDrawerIconVisible;
                ScannerVisible = LastConfiguration.IsScannerIconVisible;
                DateAndTimeVisible = LastConfiguration.IsDateTimeVisible;
                SalePeriodVisible = LastConfiguration.IsSalePeriodVisible;
              //  TenantTerminalInfoVisible = LastConfiguration.IsTenantAndTerminalInfoVisible;
                MainLayout.HeaderConfigurationData = LastConfiguration;
            }
        }

        private void RegisterEvent()
        {
            if (DrawerService != null)
            {
                DrawerService.PrinterStateChanged += OnPrinterStateChanged;
            }
        }

        /// <summary>
        /// This method is used to dispose the timer when the component is disposed.
        /// </summary>
        protected override void UnregisterEvents()
        {
            base.UnregisterEvents();
            if (DrawerService != null)
            {
                DrawerService.PrinterStateChanged -= OnPrinterStateChanged;
            }
        }
        private void OnPrinterStateChanged(object? sender, PrinterStateEventArgs e) => InvokeAsync(StateHasChanged);
    }

    public class HeaderConfig : LocalConfigBase
    {
        public IDictionary<string,bool>? HeaderConfiguraitonData { get; set; }
    }
}
