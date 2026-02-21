using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Nextended.Core.Extensions;
using StoreApi.Code;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;
using static Google.Rpc.Context.AttributeContext.Types;
using static QRCoder.PayloadGenerator;

namespace StoreUI.Pages.Pages.Transaction
{
    public partial class TransactionsListEmailDialog
    {
        [Inject] private ISnackbar? Snackbar { get; set; }

        /// <summary>
        /// Gets or sets the transaction search request used for filtering 
        /// and sending transaction data via email.
        /// 
        /// Use of this param:
        /// This parameter is used to specify the search and filter criteria
        /// for transactions that will be sent to the provided email addresses. 
        /// 
        /// It contains all necessary information such as date range, merchant,
        /// payment type, and other filters to retrieve the relevant transaction
        /// records for emailing.
        /// </summary>
        [Parameter]
        public TransactionSearchRequest Request { get; set; } = new TransactionSearchRequest();

        /// <summary>
        /// Gets or sets the TransactionsApi instance used for transaction operations.
        ///
        /// Use of this param:
        /// This parameter provides access to transaction-related API methods,
        /// such as retrieving, filtering, exporting, and emailing transaction records. 
        /// 
        /// It is used throughout the dialog to perform backend operations based on 
        /// user actions, including sending filtered transaction data to specified email
        /// addresses.
        /// </summary>
        [Parameter]
        public TransactionsApi TransactionApi { get; set; } = new TransactionsApi();

        /// <summary>
        /// Gets or sets the MudDialogInstance used for dialog operations.
        /// 
        /// Use of this param:
        /// This parameter provides access to the dialog instance, enabling
        /// dialog control actions such as closing, cancelling, or returning
        /// results from the dialog. It is essential for managing the dialog's
        /// lifecycle and user interactions within the TransactionsListEmailDialog
        /// component.
        /// </summary>
        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        /// <summary>
        /// Gets or sets the list of email addresses to which the transaction data
        /// will be sent.
        /// 
        /// Use of this param:
        /// This parameter is used to collect and store the email addresses entered 
        /// by the user.
        /// 
        /// The list is utilized when sending filtered transaction records via email, ensuring
        /// that the transaction data is delivered to all specified recipients.
        /// </summary>
        private List<string> EmailIdList { get; set; } = new List<string>();

        /// <summary>
        /// Gets or sets a value indicating whether the dialog is in a loading state.
        /// 
        /// Use of this param:
        /// This parameter is used to control the UI loading indicator while asynchronous
        /// operations (such as sending transaction data via email) are in progress.
        /// 
        /// It helps prevent duplicate actions and provides feedback to the user that
        /// a background process is running.
        /// </summary>
        private bool IsLoading = false;

        /// <summary>
        /// Closes or cancels the transaction email dialog.
        /// 
        /// Use of this param:
        /// This method is used to close the dialog when the user clicks the 
        /// close or cancel button.
        /// 
        /// From where it is being called:
        /// Typically called from the UI event handler for the dialog's close
        /// or cancel button.
        /// </summary>
        private void OnClickOfCloseOrCancel()
        {
            MudDialog.Close(DialogResult.Cancel());
        }

        /// <summary>
        /// Sends transaction data to the specified email addresses.
        /// 
        /// Use of this param:
        /// This method is used to send filtered transaction records via email
        /// to the addresses provided in the EmailIdList.
        /// 
        /// From where it is being called:
        /// Typically called from the UI event handler when the user clicks the
        /// "Send Email" button in the dialog.
        /// </summary>
        private async void OnClickOfSendEmail()
        {
            if (EmailIdList.IsNullOrEmpty() || Snackbar == null)
            {
                return;
            }

            IsLoading = true;
            Request.EmailTo = string.Join(",", EmailIdList);
            var result = await TransactionApi.GetTransactionThroughEmail(Request);
            if (Snackbar != null)
            {
                if (result != null && result.IsSuccess && result.Data != null)
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.TopCenter;
                    Snackbar?.Add(message: Strings.EmailListSentSuccessfully, Severity.Success);
                }
                else
                {
                    Snackbar.Configuration.PositionClass = Defaults.Classes.Position.TopCenter;
                    Snackbar?.Add(message: Strings.EmailListSentFailure, Severity.Error);
                }
            }

            IsLoading = false;

            MudDialog.Close(DialogResult.Ok(Request));
        }

        /// <summary>
        /// Closes or cancels the transaction email dialog.
        /// 
        /// Use of this param:
        /// This method is used to close the dialog when the user clicks the 
        /// close or cancel button.
        /// 
        /// From where it is being called:
        /// Typically called from the UI event handler for the dialog's close
        /// or cancel button.
        /// </summary>
        private void OnClickOfCancel()
        {
            MudDialog.Close(DialogResult.Cancel());
        }

        /// <summary>
        /// Validates the email address entered as a chip text in the dialog.
        /// 
        /// Use of this param:
        /// This method is used to check whether the entered chip text is a valid email address
        /// according to the allowed email pattern defined in <see cref="AppStrings.AllowedEmailPattern"/>.
        /// 
        /// From where it is being called:
        /// Typically called from the UI event handler when the user attempts to add an email address
        /// as a chip in the email list input field.
        /// 
        /// <param name="text">The email address text entered by the user.</param>
        /// Returns <c>true</c> if the text is a valid email address; otherwise, <c>false</c>.
        /// </summary>
        private bool OnInsertOfTheChipText(string text)
        {
            if (!text.IsNullOrEmpty() && Regex.IsMatch(text, AppStrings.AllowedEmailPattern))
            {
                return true;
            }
            return false;
        }

        private void OnEmailIdListChange(List<string> emailList)
        {
            //Kept this method for value change...
        }
    }
}
