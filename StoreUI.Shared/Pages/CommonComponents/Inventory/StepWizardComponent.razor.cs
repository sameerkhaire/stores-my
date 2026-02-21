using Common.Utility.Models.GeneralModels;
using Microsoft.AspNetCore.Components;
using StoresUI.Shared.Utils;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.CommonComponents.Inventory
{
    public partial class StepWizardComponent
    {
        /// <summary>
        /// This param requires list of details such as wizard step index i.e. 1, 2, 3 etc,
        /// Also Title and the step status 
        /// 
        /// For Status: Complete, the UI rendered will be with check mark with green background
        /// For Status: Inprogress, the UI rendered will be index with blue background
        /// For Status: Pending, the UI rendered will be index mark with gray background
        /// 
        /// depending upon the status, it will also alter the path style between two steps.
        /// 
        /// This param must be provided from the calling component as based on this list, the UI
        /// is being rendered.
        /// </summary>
        [Parameter, Required]
        public List<WizardStepModel> WizardStepList { get; set; } = new List<WizardStepModel>();

        /// <summary>
        /// Based on the status of current step, the UI class of the particular step is updated.
        /// 
        /// Here, Completed status is not considered as this style is applicable to the step with
        /// index on it instead of check mark.
        /// </summary>
        /// <param name="status">
        /// 0 = Pending status
        /// 1 = Inprogrss status
        /// 2 = Completed status
        /// </param>
        /// <returns>
        /// This method returns the respective style based on status which is being used in Class of 
        /// UI component
        /// </returns>
        private string GetStepStyleClass(int status)
        {
            return status == (int)WizardStepStatusEnum.Pending 
                ? "wizard-step-pending-style center-horizontal center-vertical" 
                : "wizard-step-inprogress-style center-horizontal center-vertical";
        }

        /// <summary>
        /// Based on the status of current step, the UI class of the particular step's path is updated.
        /// </summary>
        /// <param name="status">
        /// 0 = Pending status
        /// 1 = Inprogrss status
        /// 2 = Completed status
        /// </param>
        /// <returns>
        /// This method returns the respective style based on status which is being used in Class of 
        /// UI component
        /// </returns>
        private string GetStepPathStyleClass(int status)
        {
            return status == (int)WizardStepStatusEnum.Completed
                ? "wizard-step-next-path-style mt-7"
                : "wizard-step-pending-path-style mt-7";
        }
    }
}
