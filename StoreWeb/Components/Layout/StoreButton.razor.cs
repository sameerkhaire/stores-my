using Microsoft.AspNetCore.Components;
using MudBlazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Components.Layout
{
    public partial class StoreButton
    {
        [Parameter] public Variant Variant { get; set; } = Variant.Filled;
        [Parameter] public Color Color { get; set; } = Color.Primary;
        [Parameter] public RenderFragment ChildContent { get; set; }
        [Parameter] public EventCallback OnClick { get; set; }
    }
}
