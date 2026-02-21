using Microsoft.AspNetCore.Components;
using MudBlazor;
using StoreInterface.Models.Color;
using StoresUI.Shared.Resources;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;       

namespace StoreUI.Pages.Pages.CommonComponents.ScreenLayout
{
    public partial class FontSelector
    {
        [Parameter] public string Label { get; set; } = Strings.FontColor;
        [Parameter] public IEnumerable<string>? Items { get; set; }

         private string _value;
        [Parameter] public string FontValue { 
            get { 
            return _value;
            } set { 
                if(_value!= value) { 
                    _value = value;
                    FontValueChanged.InvokeAsync(value);
                }
            } 
        }
        [Parameter]
        public EventCallback<string> FontValueChanged { get; set; }
        [Parameter] public string? ErrorText { get; set; }
        [Parameter] public string? Placeholder { get; set; }
        [Parameter] public string? AdornmentIcon { get; set; } = Icons.Material.Filled.KeyboardArrowDown;
        [Parameter] public Variant Variant { get; set; } = Variant.Outlined;
        [Parameter] public Margin Margin { get; set; } = Margin.Dense;
        [Parameter] public Func<string, string>? ItemTextSelector { get; set; } = x => x?.ToString() ?? string.Empty;

    }
}
