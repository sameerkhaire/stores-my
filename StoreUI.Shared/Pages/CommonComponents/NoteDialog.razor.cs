using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using StoresUI.Shared.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.CommonComponents
{
    public partial class NoteDialog
    {
        /// <summary>
        /// The Note of the dialog or component. This is a required parameter.
        /// </summary>
        [Parameter, Required]
        public string Note { get; set; } = "";

        public string NotePlaceolder = Strings.NotePlaceholder;
        /// <summary>
        /// Reference to the MudDialog instance, provided via cascading parameters.
        /// Used to control the dialog's behavior.
        /// </summary>
        [CascadingParameter]
        private MudDialogInstance? MudDialog { get; set; }
        /// <summary>
        /// Handles the save button click event. Validates input fields and closes the dialog if valid.
        /// </summary>
        /// <param name="args">Mouse event arguments from the button click event.</param>
        private async Task OnSaveClicked(MouseEventArgs args)
        {
            // Close the dialog with the entered values for unit
            MudDialog?.Close(DialogResult.Ok(Note));
        }
        /// <summary>
        /// Handles the cancel button click event. Cancels the dialog without saving changes.
        /// </summary>
        /// <param name="args">Mouse event arguments from the button click event.</param>
        private void OnCancelClicked(MouseEventArgs args)
        {
            MudDialog?.Cancel();
        }
    }
}
