using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;
using StoreApi;
using StoreInterface.Models.Trans;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.Transaction;

/// <summary>
/// Dialog component for sending transaction receipts via email.
/// </summary>
public partial class EmailReceiptDialog : ComponentBase
{
    #region Properties

    /// <summary>
    /// Snackbar service for showing notifications.
    /// </summary>
    [Inject] private ISnackbar? Snackbar { get; set; }

    /// <summary>
    /// The MudDialog instance for controlling the dialog.
    /// </summary>
    [CascadingParameter] private MudDialogInstance? MudDialog { get; set; }

    /// <summary>
    /// The transaction ID for which the receipt will be sent.
    /// </summary>
    [Parameter, Required] public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// List of email addresses to send the receipt to.
    /// </summary>
    private List<string> EmailAddresses { get; set; } = [];
    
    /// <summary>
    /// Indicates whether the share button is enabled.
    /// </summary>
    private bool IsShareEnabled => !string.IsNullOrWhiteSpace(TransactionId) && EmailAddresses.Count > 0;
    
    /// <summary>
    /// Indicates whether the dialog is in a loading state.
    /// </summary>
    private bool IsLoading { get; set; }
    
    private string _emailErrorText = string.Empty;

    private string EmailErrorText
    {
        get => _emailErrorText;
        set
        {
            if (_emailErrorText == value)
                return;

            _emailErrorText = value;
            _ = InvokeAsync(StateHasChanged);
        }
    }

    /// <summary>
    /// Gets the CSS class for the share button based on its enabled state.
    /// </summary>
    private string ShareButtonClass =>
        new CssBuilder()
            .AddClass("positive-green-enabled-button", IsShareEnabled)
            .AddClass("positive-green-disabled-button", !IsShareEnabled)
            .ToString();

    #endregion

    /// <summary>
    /// Closes the dialog.
    /// </summary>
    private void Close()
    {
        MudDialog?.Close();
    }
    
    /// <summary>
    /// Handles the event when email addresses are entered.
    /// </summary>
    /// <param name="emails">The list of entered email addresses.</param>
    private async Task OnEmailEntered(List<string> emails)
    {
        EmailAddresses = emails;
        await InvokeAsync(StateHasChanged);
    }
    
    /// <summary>
    /// Validates the inserted chip text as an email address.
    /// </summary>
    /// <param name="text">The text to validate.</param>
    /// <returns>True if the text is a valid email, otherwise false.</returns>
    private bool OnEmailValidation(string text)
    {
        var isValid = !string.IsNullOrEmpty(text) && Regex.IsMatch(text, AppStrings.AllowedEmailPattern);
        
        EmailErrorText = !isValid ? Strings.InvalidEmailId : string.Empty;

        return isValid;
    }

    /// <summary>
    /// Sends the transaction receipt email asynchronously.
    /// </summary>
    private async Task SendAsync()
    {
        if (!IsShareEnabled)
            return;
        
        IsLoading = true;
        
        var request = new TransactionReceiptEmailRequest
        {
            EmailTo = string.Join(",", EmailAddresses),
            TransactionOrBatchId = TransactionId,
            Format = "pdf"
        };

        var response = await TerminalData.DataApi.TransactionReceiptEmail(req: request);

        if (Snackbar != null)
        {
            Snackbar.Configuration.PositionClass = Defaults.Classes.Position.TopCenter;
        }

        if (response.IsError)
        {
            IsLoading = false;
            Snackbar?.Add(message: response.Error?.Message ?? Strings.EmailListSentFailure, severity: Severity.Error);
            return;
        }
        
        IsLoading = false;

        Snackbar?.Add(message: Strings.TransactionSummaryEmailedSucces, severity: Severity.Success);
        
        Close();
    }

    #region Helpers

    /// <summary>
    /// Gets the default dialog options for the email receipt dialog.
    /// </summary>
    /// <returns>The default <see cref="DialogOptions"/>.</returns>
    public static DialogOptions DefaultDialogOptions()
    {
        return new DialogOptions
        {
            NoHeader = true,
            FullWidth = true,
            CloseButton = false,
            BackdropClick = true,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Small,
            BackgroundClass = "background-blur-class"
        };
    }

    #endregion
}