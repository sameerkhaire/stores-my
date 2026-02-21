
using MarketplaceModels.Transaction;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreApi;
using StoreInterface.Enums;
using StoreInterface.Models.Trans;
using StoreUI.Pages.Components.Printer;
using StoreUI.Pages.Navigation;
using StoreUI.Pages.Pages.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class LastTransactions
    {
        [Inject] protected IWidgetState? WidgetState { get; set; }
        [Inject] NavigationManager NavigationManager { get; set; }

        /// <summary>
        /// Indicates if there is an error related to the drawer.
        /// </summary>
        private bool HasError { get; set; }

        private string ErrorMessage { get; set; }

        #region Parameters

        [Parameter] public double ComponentWidth { get; set; }

        /// <summary>
        /// The callback that is invoked when a transaction receipt needs to be printed.
        /// </summary>
        [Parameter] public EventCallback<TransactionModel> OnPrintTransactionReceipt { get; set; }

        #endregion

        public List<TransactionModel> TransactionList { get; set; } = new List<TransactionModel>();

        private bool _isListLoading;
        public bool IsListLoading
        {
            get => _isListLoading;
            set
            {
                _isListLoading = value;
                InvokeAsync(StateHasChanged);
            }
        }

        protected override async Task OnInitializedAsync()
        {
            RegisterEvent();
            await GetLastTransactions();
        }

        private void RegisterEvent()
        {
            WidgetState?.RegisterEvent("CartRefresh", RefreshWidget);
        }

        private async Task PrintReceipt(TransactionModel transaction)
        {
            if (OnPrintTransactionReceipt.HasDelegate)
                await OnPrintTransactionReceipt.InvokeAsync(transaction);

        }

        /// <summary>
        /// This method is used to get the last 5 transactions (terminal specific) from the API and set the TransactionList property.
        /// </summary>
        /// <returns></returns>
        private async Task GetLastTransactions()
        {
            HasError = false;
            IsListLoading = true;
            TransactionList.Clear();
            await InvokeAsync(StateHasChanged);

            var res = await TerminalData.DataApi.TransactionSearch(new TransactionSearchRequest()
            {
                Offset = 0,
                Order = -1,
                Limit = 5,
                IncludeInactive = false,
                TerminalId = TerminalData.DataApi.StoreUser.TerminalId 
            });
            
            if (res == null)
            {
                return;
            }

            if (res.IsError)
            {
                HasError = true;
                ErrorMessage = res.Error?.Message ?? "";
                await InvokeAsync(StateHasChanged);
                return;
            }
            
            foreach (var item in res.Data)
            {
                var response = await TerminalData.DataApi.TransactionGet(new StoreInterface.Models.Trans.TransactionIdRequest() { TransactionId = item.TransactionId });
                if (response.IsSuccess && response.Data!=null)
                {
                    item.Items = response.Data.Items;
                }
                TransactionList.Add(item);
            }

            IsListLoading = false;
            await InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// This method is called when the view button is clicked. This will navigate to the transactions list page.
        /// </summary>
        private void OnViewTransactionsClicked()
        {
            NavigationManager.NavigateTo(Routes.Transaction.Transactions);
        }

        /// <summary>
        /// This method is called when a transaction item is clicked. This will navigate to the transaction details page.
        /// </summary>
        /// <param name="transaction"></param>
        private void OnTransactionClicked(TransactionModel transaction)
        {
            NavigationManager.NavigateTo(Routes.Transaction.TransactionDetails.Replace("{transactionId}", transaction.TransactionId.ToString()));
        }

        private string GetLocalTime(DateTime dateTime)
        {
            var localtime = TerminalData.DataApi.StoreUser.TimeUtcToUser(dateTime);
            return localtime.ToString("MM/dd/yyyy hh:mm tt");
        }

        public async Task RefreshWidget()
        {
            await GetLastTransactions();
        }

    }
}
