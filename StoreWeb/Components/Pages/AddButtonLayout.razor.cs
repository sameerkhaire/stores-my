using Common.models;
using Common.resources;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreWeb.Components.Pages { 

  public partial class AddButtonLayout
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


    public IEnumerable<string> OnClickValidate(string Name)
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            IsValidateName = true;
            IsValidate = false;
            ErrorName = "Name is required.";
        }
        else if (Name.Length < 1 || Name.Length > 50)
        {
            IsValidateName = true;
            IsValidate = false;
            ErrorName = "Name must be between 1 and 50 characters.";
        }
        else
        {
            IsValidateName = false;
            IsValidate = true;
            ErrorName = "No Error";
        }
        yield return ErrorName;
    }

    public ButtonLayoutItem PrepareItem()
    {
        var item = new ButtonLayoutItem();
        item.ButtonLayoutName = Name;
        item.Description = Description;
        item.AdditionalInfo = AdditionalInfo;
        item.AddButton = AddButton;
        item.ShowPrice = ShowPrice;
        item.ShowImage = ShowImage;
        item.Actions = new List<int> { 0, 1 };
        return item;
    }

        public bool IsValidate { get; set; } = false;
        MudForm MudForm;
        ButtonLayoutItem model = new ButtonLayoutItem();
        ButtonLayoutItem? oldData = new ButtonLayoutItem();

        [Parameter, SupplyParameterFromQuery(Name = "buttonLayout")]
        public string ButtonLayout { get; set; }

        protected override void OnInitialized()
        {
            if (!string.IsNullOrEmpty(ButtonLayout))
            {
                oldData = System.Text.Json.JsonSerializer.Deserialize<ButtonLayoutItem>(ButtonLayout);
                if (oldData != null) { 
                    model.ButtonLayoutName = oldData.ButtonLayoutName;
                    model.Description = oldData.Description;
                    model.AdditionalInfo = oldData.AdditionalInfo;
                    model.ShowPrice = oldData.ShowPrice;    
                    model.ShowImage = oldData.ShowImage;
                    model.Actions = oldData.Actions;
                    model.ItemName = oldData.ItemName;  
                    model.AddButton = oldData.AddButton;    
                    model.Id = oldData.Id;
                }
            }
        }

    }
}