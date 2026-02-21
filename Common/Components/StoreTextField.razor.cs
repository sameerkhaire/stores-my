using Microsoft.AspNetCore.Components;
using MudBlazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Common.Components
{
    public partial class StoreTextField
    {
        [Parameter] public string Value { get; set; }
        [Parameter] public EventCallback<string> ValueChanged { get; set; }

        [Parameter] public int Lines { get; set; } = 1; 

        [Parameter] public string Label { get; set; } = string.Empty; // Default label
        [Parameter] public Variant Variant { get; set; } = Variant.Outlined; // Default variant
        [Parameter] public Margin Margin { get; set; } = Margin.Dense; // Default margin

        [Parameter] public bool Disabled { get; set; } = false; // Optional disabled flag

        [Parameter] public string TopLabel { get; set; } = string.Empty;

        [Parameter] public bool IsCompulsary { get; set; } = false;
        [Parameter] public string RequiredMessage {  get; set; } = string.Empty;
        [Parameter] public string Validation { get; set; } = string.Empty;    

        [Parameter] public bool IsError { get; set; } = false;
        [Parameter] public string ErrorMessage {  get; set; } = string.Empty;
    }
}
