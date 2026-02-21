using Common.Utility.Models.ScreenLayoutModels;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreInterface.Models.Color;
using System.ComponentModel.DataAnnotations;


namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout
{
    public partial class LayoutSwitch
    {
        [CascadingParameter]
        private MudDialogInstance MudDialog { get; set; }

        [Inject] public IDialogService DialogService { get; set; }

        [Parameter]
        public LayoutSwitchModel? LayoutSwitchModel { get; set; }

      
        [Parameter]
        public List<ColorModel>? Colors { get; set; } = new List<ColorModel>();

        [Parameter]
        public List<string>? FontSizes { get; set; } = new List<string>();
    }

}
