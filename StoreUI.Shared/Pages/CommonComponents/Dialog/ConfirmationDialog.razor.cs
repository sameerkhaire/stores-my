using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace StoreUI.Pages.Pages.CommonComponents.Dialog;

public partial class ConfirmationDialog : ComponentBase
{
    #region Fields

    [CascadingParameter] MudDialogInstance? MudDialog { get; set; }

    #endregion

    #region Properties

    /// <summary>
    /// Title of the confirmation dialog. This is shown as the main heading.
    /// </summary>
    [Parameter, Required] public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Message displayed to the user for confirmation.
    /// </summary>
    [Parameter, Required] public string Message { get; set; } = string.Empty;

    #endregion

    /// <summary>
    /// Called when the user cancels the dialog.
    /// Closes the dialog with a "Canceled" result.
    /// </summary>
    private void Cancel()
    {
        MudDialog!.Cancel();
    }

    /// <summary>
    /// Called when the user confirms the dialog.
    /// Closes the dialog with a DialogResult of Ok(true).
    /// </summary>
    private void Confirm()
    {
        MudDialog!.Close(DialogResult.Ok(true));
    }

    #region Helpers

    /// <summary>
    /// Provides default dialog options for the confirmation dialog:
    /// - No close button or escape key to enforce decision
    /// - Full width and small max width
    /// - No header, with custom background class
    /// </summary>
    public static DialogOptions ConfirmationDialogOptions()
    {
        return new DialogOptions
        {
            BackdropClick = false,
            CloseButton = false,
            MaxWidth = MaxWidth.Small,
            CloseOnEscapeKey = false,
            FullWidth = true,
            NoHeader = true,
            BackgroundClass = "background-blur-class"
        };
    }

    /// <summary>
    /// Creates strongly typed parameters for the confirmation dialog,
    /// including title and message.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="message">The dialog message text.</param>
    public static DialogParameters<ConfirmationDialog> ConfirmationDialogParameters(string title, string message)
    {
        return new DialogParameters<ConfirmationDialog>
        {
            { x => x.Title, title },
            { x => x.Message, message }
        };
    }

    #endregion
}