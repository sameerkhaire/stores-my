using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Drawer;
using StoresUI.Shared.Resources;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;

namespace StoreUI.Pages.Pages.Drawer.OpenDrawer
{
    public partial class OpenDrawer : AuthPageBase
    {

        #region Properties

        /// <summary>
        /// Today's date in a short date format. i.e: MM/DD/YYYY
        /// </summary>
        private static string TodayDate => TerminalData.DataApi.StoreUser
            .TimeUtcToUser(DateTime.UtcNow).ToString("MM/dd/yyyy");

        /// <summary>
        /// Indicates whether the option to reopen a drawer is enabled.
        /// </summary>
        /// <returns>
        /// true : If there is an existing drawer session for today that was previously closed but not settled/finalized.
        /// </returns>
        private bool IsReOpenDrawerEnable { get; set; }

        /// <summary>
        /// The current responsive breakpoint for the UI.
        /// </summary>
        private Breakpoint CurrentBreakpoint { get; set; } = Breakpoint.Always;

        /// <summary>
        /// Indicates if the option to other day drawer is enabled based on the current breakpoint.
        /// </summary>
        private bool IsOtherDayDrawerEnable => CurrentBreakpoint >= Breakpoint.Sm;

        /// <summary>
        /// The label shown in mobile view when the other day drawer option is disabled.
        /// </summary>
        private string OtherDayDrawerMobileViewLabel =>
            IsOtherDayDrawerEnable ? string.Empty : Strings.MobileViewDisabledMessage;

        #endregion

        #region Callback Methods

        protected override async Task OnAuthenticatedInitializedAsync()
        {
            if (MainLayout != null)
            {
                MainLayout.AppBarTitle = Strings.Drawer;
            }
            await IsBusyFor(async () =>
            {
                await FetchClosedDrawersForToday();
            });
        }

        /// <summary>
        /// Opens New Drawer Dialog.
        /// </summary>
        private void OpenNewDrawer()
        {
            NavigationManager?.NavigateTo(Routes.Drawers.OpenNewDrawer);
        }

        /// <summary>
        /// Re-Opens drawer session dialog for today.
        /// </summary>
        private async Task ReOpenTodayDrawer()
        {
            // Check if the user has permission to re-open a drawer.
            var hasReOpenPermission = TerminalData.DataApi.StoreUser.HasAnyPermissions(Permission.DrawerReOpen);

            if (!hasReOpenPermission)
            {
                await ShowDialog(title: Strings.PermissionDenied,
                    contentText: Strings.PermissionDeniedForReOpen,
                    showNegativeButton: false,
                    positiveBtnText: Strings.Ok,
                    negativeBtnText: null);
                return;
            }

            await IsBusyFor(async () =>
            {
                //Passing the terminal id for the non-browser devices.
                //and user id for the browser.
                var searchDrawerRequest = new DrawerSearchRequest
                {
                    Order = -1, // fetching the latest drawer
                    Status = "closed",
                    UserId = OperatingSystem.IsBrowser() ? TerminalData.DataApi.StoreUser.Email : null,
                    TerminalId = OperatingSystem.IsBrowser() ? null : TerminalData.DataApi.StoreUser.TerminalId
                };

                var response = await TerminalData.DataApi.DrawerSearch(searchDrawerRequest);

                if (response is { IsError: true })
                {
                    await ShowDialog(title: Strings.DrawerError,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);

                    return;
                }

                var userUtcDateToday = TerminalData.DataApi.StoreUser.TimeUtcUserToday();
                var dateOnlyToday = DateOnly.FromDateTime(DateTime.UtcNow);

                var latestDrawer = response.Data?.FirstOrDefault();

                var canReOpen = latestDrawer is { Open: false } &&
                                latestDrawer?.DrawerDate == dateOnlyToday;

                if (!canReOpen)
                {
                    await ShowDialog(title: Strings.ReOpenDrawerError,
                        contentText: Strings.NoClosedDrawerForToday,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                //Note: Taking the lastest drawer for the consideration.
                var drawerId = latestDrawer?.DrawerId ?? string.Empty;

                //Re-Open Drawer
                var request = new DrawerIdRequest
                {
                    DrawerId = drawerId
                };
                var reOpenResponse = await TerminalData.DataApi.DrawerReOpen(request);

                if (reOpenResponse.IsError)
                {
                    await ShowDialog(title: Strings.ReOpenDrawerError,
                        contentText: reOpenResponse.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);

                    return;
                }

                var drawer = reOpenResponse.Data;
                IsReOpenDrawerEnable = reOpenResponse.Data?.Open == false;
                DrawerService?.ApplyServerState(drawer);
            });

            NavigateTo(Routes.NavRoutes.Home, replace: true);
        }

        /// <summary>
        ///  Opens a screen to show previously closed drawer sessions on other dates.
        /// </summary>
        private void OpenOtherDayDrawer()
        {
            NavigationManager?.NavigateTo(Routes.Drawers.OpenOtherDayDrawer);
        }

        private void OnBreakPointChanged(Breakpoint breakpoint)
        {
            CurrentBreakpoint = breakpoint;
        }

        private void OnDateSelection(MouseEventArgs obj)
        {
        }

        private async Task FetchClosedDrawersForToday()
        {
            await IsBusyFor(async () =>
            {
                var dateOnlyToday = DateOnly.FromDateTime(DateTime.UtcNow);

                //Passing the terminal id for the non-browser devices.
                //and user id for the browser.
                var searchDrawerRequest = new DrawerSearchRequest
                {
                    StartDate = dateOnlyToday,
                    EndDate = dateOnlyToday,
                    Order = -1, // fetching the latest drawer
                    Status = "closed",
                    UserId = OperatingSystem.IsBrowser() ? TerminalData.DataApi.StoreUser.Email : null,
                    TerminalId = OperatingSystem.IsBrowser() ? null : TerminalData.DataApi.StoreUser.TerminalId
                };

                var response = await TerminalData.DataApi.DrawerSearch(searchDrawerRequest);

                if (response is { IsError: true })
                {
                    await ShowDialog(title: Strings.DrawerError,
                        contentText: response.Error?.Message ?? string.Empty,
                        showNegativeButton: false,
                        positiveBtnText: Strings.Ok,
                        negativeBtnText: null);
                    return;
                }

                //Note: For now taking the lastest drawer for the consideration.
                var latestDrawer = response.Data?.FirstOrDefault();
                IsReOpenDrawerEnable = latestDrawer is { Open: false } &&
                                       latestDrawer.DrawerDate == dateOnlyToday;
            });
        }

        #endregion
    }
}