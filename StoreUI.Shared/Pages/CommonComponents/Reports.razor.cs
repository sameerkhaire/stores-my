using Common.Utility.Models.PowerBi;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using StoreApi;
using StoreInterface.Models.Report;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Interfaces;
using StoreUI.Pages.Pages.Base;
using System.Web;

namespace StoreUI.Pages.Pages.CommonComponents
{
    public partial class Reports : AuthPageBase
    {
        #region Fields and Properties
        /// <summary>
        /// JavaScript runtime for JS interop.
        /// </summary>
        [Inject] public IJSRuntime JSRuntime { get; set; }

        /// <summary>
        /// Indicates whether a report is currently loading.
        /// </summary>
        private bool _isReportLoading = false;
        public bool IsReportLoading
        {
            get { return _isReportLoading; }
            set
            {
                _isReportLoading = value;
                InvokeAsync(StateHasChanged);
            }
        }

        /// <summary>
        /// List of available Power BI reports.
        /// </summary>
        private List<PowerBiReportModel> _reportsList = new();
        public List<PowerBiReportModel> ReportsList
        {
            get { return _reportsList; }
            set { _reportsList = value; }
        }

        /// <summary>
        /// The currently selected Power BI report.
        /// </summary>
        private PowerBiReportModel? _selectedReport;
        public PowerBiReportModel? SelectedReport
        {
            get { return _selectedReport; }
            set
            {
                _selectedReport = value;
                if (_selectedReport != null)
                {
                    _ = LoadSelectedReport(_selectedReport);
                }
            }
        }
        /// <summary>
        /// List of available Power BI reports.
        /// </summary>
        private List<PowerBIPagesModel> _pagesList = new();
        public List<PowerBIPagesModel> PagesList
        {
            get { return _pagesList; }
            set { _pagesList = value; }
        }

        /// <summary>
        /// The currently selected Power BI report.
        /// </summary>
        private PowerBIPagesModel? _selectedPage;
        public PowerBIPagesModel? SelectedPage
        {
            get { return _selectedPage; }
            set
            {
                _selectedPage = value;
                _ = ChangePage(SelectedPage.PageId);
            }
        }
        /// <summary>
        /// These parameters are used for embedding the Power BI report with new added power bi component
        /// </summary>
        private string? ContainerId { get; set; }
        private string? ReportId { get; set; }
        private string? EmbedToken { get; set; }
        private string? EmbedURL { get; set; }
        private bool IsDataAvailable { get; set; }
        [Inject] public IHostEnvironment HostEnvironment { get; set; }
        private bool FirstRender { get; set; }
        #endregion

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            await base.OnAuthenticatedInitializedAsync();

            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = "Reports";
            }
            SelectedReport = null;


            await GetReportsList();
        }

        /// <summary>
        /// Loads the list of available Power BI reports from the API.
        /// </summary>
        private async Task GetReportsList()
        {
            try
            {
                FirstRender = true;
                SetLoading();

                var res = await TerminalData.DataApi.ReportGet();
                if (res.IsSuccess && res.Data != null)
                {
                    ReportsList = res.Data.Reports;
                }
                else
                {
                    await ShowDialog(Strings.Error,res.Error?.Message ?? Strings.ErrorFetchingReports ,false,Strings.Ok,"");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Exception while loading list of reports: {ex.Message}");
            }
            finally
            {
                SetLoading(false);
            }
        }

        /// <summary>
        /// Loads and embeds the selected Power BI report using JS interop.
        /// </summary>
        /// <param name="report">The selected Power BI report model.</param>
        private async Task LoadSelectedReport(PowerBiReportModel report)
        {
            try
            {
                IsReportLoading = true;
                IsDataAvailable = false;

                var reportDetails = await TerminalData.DataApi.ReportGetEmbed(new PowerBiReportIdRequest
                {
                    ReportId = report.ReportId
                });

                if (reportDetails.IsSuccess && reportDetails.Data != null && !string.IsNullOrEmpty(reportDetails.Data.EmbedToken) && !string.IsNullOrEmpty(reportDetails.Data.EmbedUrl))
                {
                    IsReportLoading = false;

                    //Generate a unique container ID for the Power BI report
                    ContainerId = $"powerbi-container-{Guid.NewGuid().ToString()}";
                    ReportId = GetReportIdFromUrl(reportDetails.Data.EmbedUrl);
                    EmbedURL = reportDetails.Data.EmbedUrl;
                    EmbedToken = reportDetails.Data.EmbedToken;
                    IsDataAvailable = true;

                    await InvokeAsync(StateHasChanged);
                }
                else
                {
                    await ShowDialog(Strings.Error, Strings.ReportLoadingFailedError, false, Strings.Ok, "");
                }
            }
            catch (Exception ex)
            {
                SelectedReport = null;
                // Handle exceptions appropriately
                Console.WriteLine($"Error embedding Power BI report: {ex.Message}");
            }
            finally
            {
                IsReportLoading = false;
            }
        }

        /// <summary>
        /// This method extracts the reportId parameter from a given Power BI embed URL.
        /// </summary>
        /// <param name="embedUrl"></param>
        /// <returns> Returns the reportId as strings</returns>
        public static string? GetReportIdFromUrl(string embedUrl)
        {
            if (string.IsNullOrWhiteSpace(embedUrl))
                return null;

            var uri = new Uri(embedUrl);
            var queryParams = HttpUtility.ParseQueryString(uri.Query);

            return queryParams["reportId"];
        }

        private async void OnComponentRendered()
        {
            string subdomain;
            if (OperatingSystem.IsBrowser())
            {
                subdomain = GetSubdomain(HostEnvironment.BaseAddress);
#if DEBUG
                if (HostEnvironment.BaseAddress.Contains("localhost", StringComparison.InvariantCultureIgnoreCase) || HostEnvironment.BaseAddress.Contains("172"))
                {
                    subdomain = "localhost";
                }
#endif
            }
            else
            {
                subdomain = "";
            }

            // Invoke the JavaScript function to embed the Power BI report
            await JS.InvokeVoidAsync("embedPowerBIReport", new
            {
                type = "report",
                containerId = ContainerId,
                id = ReportId,
                embedUrl = EmbedURL,
                accessToken = EmbedToken,
                tokenType = 1,
                showFilterPane = (subdomain == "dev" || subdomain == "localhost") ? true : false,
                dotNetObjectReference = DotNetObjectReference.Create(this),
                tenantId = TerminalData.DataApi.StoreUser.TenantId,
                userName = TerminalData.DataApi.StoreUser.Email,
                userLocations = TerminalData.DataApi.StoreUser.Locations .ToArray()
            });
        }

        /// <summary>
        /// This method triggers a page change in the embedded Power BI report.
        /// </summary>
        /// <param name="PageId"></param>
        /// <returns></returns>
        private async Task ChangePage(string PageId)
        {
            await JS.InvokeVoidAsync("ChangePage", SelectedPage.PageId);
        }

        /// <summary>
        /// Extracts the subdomain from the given base address.
        /// </summary>
        private string GetSubdomain(string baseAddress)
        {
            var uri = new Uri(baseAddress);
            var hostParts = uri.Host.Split('.');

            // Assuming subdomain.domain.tld (e.g., dev.i3store.com)
            if (hostParts.Length > 2)
            {
                return hostParts[0]; // First part is subdomain
            }

            // No subdomain
            return string.Empty;
        }

        /// <summary>
        /// This method is invoked from JavaScript when the report pages are loaded.
        /// </summary>
        /// <param name="pages"></param>
        [JSInvokable]
        public void OnReportPagesLoaded(List<PowerBIPagesModel> pages)
        {
            if (pages != null && pages.Count > 0)
            {
                PagesList = pages;
                StateHasChanged();
            }
            if (SelectedPage == null)
            {
                SelectedPage = PagesList.FirstOrDefault();
            }
        }

        /// <summary>
        /// This method is invoked from JavaScript when the data is selected.
        /// </summary>
        /// <param name="data"></param>
        [JSInvokable]
        public void OnDataSelected(object data)
        {
            //Handle transaction id selection in future
        }
    }

}
