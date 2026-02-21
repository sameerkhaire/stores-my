using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Color;
using StoresUI.Shared.Resources;


namespace StoreUI.Pages.Pages.CommonComponents.ScreenLayout
{
    public partial class ColorSelect
    {
        [Parameter]
        public string Label { get; set; } = Strings.FontColor;

        [Parameter]
        public List<ColorModel> Colors { get; set; } = new();

        [Parameter]
        public EventCallback<ColorModel> ColorChanged { get; set; }

        private ColorModel? _colorModel = new ColorModel() { Name = string.Empty, Value = string.Empty };
        [Parameter]
        public ColorModel? Color { get {
                return _colorModel;
            } set { 
                if(value != _colorModel)
                {
                    _colorModel = value;
                    ColorChanged.InvokeAsync(value);
                }    
            }
        }

        protected override void OnInitialized()
        {

            if (Colors != null)
            {
               Color =  Colors.FirstOrDefault((item)=>item.Value == Color.Value);
            }

            base.OnInitialized();
        }

    }
}
