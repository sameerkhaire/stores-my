using Common.resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Components
{
    public partial class ButtonLayoutConfiguration
    {
        [Parameter] public string Value { get; set; }

        [Parameter] public string Name { get; set; } = string.Empty;

        [Parameter] public string Description { get; set; } = string.Empty;
        [Parameter] public EventCallback<string> ValueChanged { get; set; }

        [Parameter] public string Label { get; set; } = "TextField"; // Default label inside text field
        [Parameter] public string TopLabel { get; set; } = ""; // Label above the text field

        [Parameter] public Variant Variant { get; set; } = Variant.Outlined; // Default variant
        [Parameter] public Margin Margin { get; set; } = Margin.Dense; // Default margin

        [Parameter] public bool Disabled { get; set; } = false; // Optional disabled flag

        [Parameter] public bool ShowImage { get; set; } = false;

        [Parameter] public bool ShowPrice { get; set; } = false;

        [Parameter] public bool AdditionalInfo { get; set; } = false;
        [Parameter] public bool AddButton { get; set; } = false;
        [Parameter] public bool ItemName { get; set; } = false;

        [Parameter] public bool IsValidateName { get; set; } = false;
        [Parameter] public bool IsValidateDesc { get; set; } = false;

        [Parameter]
        public EventCallback OnValidSubmit { get; set; }  // Parent callback for valid submit

        [Parameter]
        public EventCallback OnInvalidSubmit { get; set; }  // Parent callback for invalid submit

        [Parameter] public string ErrorName { get; set; } = AppStrings.MSG_VALID_NAME;

        [Parameter] public string ErrorDescription { get; set; } = AppStrings.MSG_VALID_DESCRIPTION;
    }
}
