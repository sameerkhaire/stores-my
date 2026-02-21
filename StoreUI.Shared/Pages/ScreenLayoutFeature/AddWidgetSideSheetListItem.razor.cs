using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using System.ComponentModel.DataAnnotations;

namespace StoreUI.Pages.Pages.ScreenLayoutFeature
{
    public partial class AddWidgetSideSheetListItem
    {



        /// <summary>
        /// This param contains all the details required to be 
        /// filled in the UI including the icon, name, and description
        /// of the list item.
        /// </summary>
        [Parameter, Required]
        public AddWidgetModel AddWidgetModelObj { get; set; }




        /// <summary>
        /// This param will be provided from the calling razor
        /// component.
        /// 
        /// This is required as need to implement the logic when
        /// any click event is performed on the view.
        /// </summary>
        [Parameter, Required]
        public EventCallback<int> OnClick { get; set; }




        /// <summary>
        /// This method will be called when clicked on the widget
        /// list item view.
        /// 
        /// As a result of method, it will invoke the click event
        /// implementations passed on through the parameter.
        /// </summary>
        private async void OnClickOfWidget()
        {
            await OnClick.InvokeAsync(AddWidgetModelObj.Id);
        }

        private string GetRootStyleClass()
        {
            return AddWidgetModelObj.IsItemSelected ? "root-stack-selected-style mt-2 mb-2" : "root-stack-unselected-style mt-2 mb-2";
        }
    }
}
