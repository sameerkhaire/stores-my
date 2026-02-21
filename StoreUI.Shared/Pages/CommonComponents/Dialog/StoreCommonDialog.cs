using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MudBlazor;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.CommonComponents.Dialog
{
    public class StoreCommonDialog
    {
        /// <summary>
        /// This method contains the general implementation of the dialog 
        /// which is used in multiple places.
        /// 
        /// This dialog shows the informative dialog to the user. As StoreGeneralDialog
        /// this method is userful for showing any warning, updates or any information to
        /// the user.
        /// </summary>
        /// 
        /// <param name="title">
        /// This param contains the title of the dialog to be visible when dialog is open.
        /// </param>
        /// 
        /// <param name="contentText">
        /// This param contains the dialog text to be shown in the dialog.
        /// </param>
        /// 
        /// <param name="showNegativeButton">
        /// This param asks whether there shall be the negative button or not.
        /// </param>
        /// 
        /// <param name="positiveBtnText">
        /// This param asks for the text to be shown on the positive button.
        /// </param>
        /// 
        /// <param name="negativeBtnText">
        /// This param asks for the text to be shown on the negative button.
        /// </param>
        /// 
        /// <returns>
        /// True : If user has given positive response.
        /// False : If user has given negative response.
        /// </returns>
        public static async Task<bool> ShowDialog(IDialogService dialogService, string title, string contentText, bool showNegativeButton, string positiveBtnText, string? negativeBtnText)
        {
            var parameters = new DialogParameters<StoreGeneralDialog>
            {
                { dialog => dialog.DialogTitle, title},
                { dialog => dialog.ContentText, contentText },
                { dialog => dialog.VariantData, Variant.Text },
                { dialog => dialog.PositiveBtnTxt, positiveBtnText },
                { dialog => dialog.IsShowNegativeButton, showNegativeButton},
                { dialog => dialog.NegativeBtnTxt, negativeBtnText ?? Strings.Cancel},
            };

            var confirmationDialog = await dialogService.ShowAsync<StoreGeneralDialog>(null, parameters, StoreGeneralDialog.GetDialogOptions());

            var result = await confirmationDialog.Result;

            return result != null && !result.Canceled;
        }
    }
}
