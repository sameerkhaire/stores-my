using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreInterface.Enums;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class ModifierComponent
    {
        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public string Class { get; set; } = string.Empty;


        /// <summary>
        /// Gets or sets the item inventory data for the current item.
        /// </summary>
        /// <param name="ItemData">
        /// This parameter provides the complete inventory details of the item being edited or created.
        /// It is used to access and manage modifier groups, validation flags, and other item-specific information within the modifier component.
        /// </param>
        [Parameter, Required]
        public ItemInventory? ItemData { get; set; }

        /// <summary>
        /// Gets or sets the modifier group model for the current item.
        /// </summary>
        /// <param name="ModifierGroup">
        /// This parameter provides the details of the modifier group being managed or edited within the component.
        /// It is used to access, display, and update the modifier group and its associated modifiers and options for the item.
        /// </param>
        [Parameter, Required]
        public ModifierGroupModel? ModifierGroup { get; set; }

        /// <summary>
        /// Gets or sets the callback that is invoked when the modifier group is changed.
        /// </summary>
        /// <param name="ModifierGroupChanged">
        /// This parameter is used to notify the parent component when any changes are made to the modifier group.
        /// It allows the parent to react to updates, such as saving changes, updating UI, or performing additional validation.
        /// </param>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel>? ModifierGroupChanged { get; set; }

        /// <summary>
        /// Gets or sets the callback that is invoked when a modifier is removed from the modifier group.
        /// </summary>
        /// <param name="OnClickOfRemoveModifier">
        /// This parameter is used to notify the parent component when a modifier is removed from the current modifier group.
        /// It allows the parent to handle the removal logic, update the UI, or perform any additional actions required when a modifier is deleted.
        /// </param>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel>> OnClickOfRemoveModifier { get; set; }

        /// <summary>
        /// Gets or sets the callback that is invoked when a modifier option is removed from a modifier in the modifier group.
        /// </summary>
        /// <param name="OnClickOfRemoveModifierOption">
        /// This parameter is used to notify the parent component when a modifier option is removed from a specific modifier within the current modifier group.
        /// It allows the parent to handle the removal logic, update the UI, or perform any additional actions required when a modifier option is deleted.
        /// </param>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel, ModifierOptionModel>> OnClickOfRemoveModifierOption { get; set; }

        /// <summary>
        /// Gets or sets the callback that is invoked when a new modifier option is added to a modifier in the modifier group.
        /// </summary>
        /// <param name="OnClickOfAddModifierOption">
        /// This parameter is used to notify the parent component when a new modifier option is added to a specific modifier within the current modifier group.
        /// It allows the parent to handle the addition logic, update the UI, or perform any additional actions required when a new modifier option is created.
        /// </param>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel>> OnClickOfAddModifierOption { get; set; }

        /// <summary>
        /// Gets or sets the callback that is invoked when a new modifier is created for the modifier group.
        /// </summary>
        /// <param name="OnClickOfCreateModifier">
        /// This parameter is used to notify the parent component when a new modifier is created within the current modifier group.
        /// It allows the parent to handle the creation logic, update the UI, or perform any additional actions required when a new modifier is added.
        /// </param>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel> OnClickOfCreateModifier { get; set; }

        /// <summary>
        /// Stores the list of validation flags for modifiers in the current modifier group.
        /// </summary>
        /// <remarks>
        /// This field is used to track validation errors and messages for each modifier within the modifier group.
        /// It helps in displaying validation feedback to the user, such as errors for modifier names or multi-select limits.
        /// The list is updated based on the current state of the modifier group and is used throughout the component to manage validation logic.
        /// </remarks>
        private List<ModifiersValidationFlag> Validations = new();

        /// <summary>
        /// Stores the multi-value limit as a string for the modifier.
        /// </summary>
        /// <remarks>
        /// This parameter is used to temporarily hold the user input for the multi-value limit of a modifier before it is validated and assigned to the actual model.
        /// It helps in binding the input field value and managing its state within the component, especially for validation and UI updates.
        /// </remarks>
        private string multiValueLimit = string.Empty;

        /// <summary>
        /// Gets or sets the multi-value limit as a string for the modifier.
        /// </summary>
        /// <param name="MultiValueLimit">
        /// This property is used to temporarily store the user input for the multi-value limit of a modifier.
        /// It is primarily used for data binding in the UI, allowing the user to enter or edit the multi-value limit before it is validated and assigned to the actual model.
        /// </param>
        public string MultiValueLimit
        {
            get { return multiValueLimit; }
            set { multiValueLimit = value; }
        }

        /// <summary>
        /// Gets the CSS class string for the modifier section container.
        /// </summary>
        /// <remarks>
        /// This property is used to apply consistent styling to the modifier section in the UI.
        /// It combines multiple CSS classes such as "box-border-style", "pa-4", and "higher-gray-background" to ensure the section has the desired appearance and layout.
        /// </remarks>
        private string ModifierSectionClass =>
            new CssBuilder()
                .AddClass("box-border-style")
                .AddClass("pa-4")
                .AddClass("higher-gray-background")
                .ToString();

        /// <summary>
        /// Gets the CSS class string for the action buttons in the modifier section.
        /// </summary>
        /// <remarks>
        /// This property is used to apply consistent styling to buttons within the modifier section.
        /// It combines the "positive-green-enabled-button" and "px-2" CSS classes to ensure buttons have a uniform look and spacing.
        /// </remarks>
        private string ButtonStyleClass =>
            new CssBuilder()
                .AddClass("px-2")
                .ToString();

        /// <summary>
        /// This method is used to update the list of validation flags for modifiers in the current modifier group
        /// whenever the component's parameters are set or updated. It ensures that the Validations field reflects
        /// the latest validation state for the modifier group being managed or edited.
        /// </summary>
        /// <remarks>
        /// This method is called automatically by the Blazor framework whenever the component's parameters are set or changed.
        /// It does not accept any parameters and does not return a value.
        /// </remarks>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (ItemData != null && ItemData.ModifierGroupsValidation != null && ModifierGroup != null)
            {
                var groupDetails = ItemData.ModifierGroupsValidation.FirstOrDefault(group => group.GroupId == ModifierGroup.GroupId) ?? new();
                Validations = groupDetails.modifiersValidationFlags;
            }
        }

        /// <summary>
        /// Handles changes to the multi-value limit input for a modifier.
        /// This method is used to validate and update the MultiSelectLimit property of a given modifier when the user changes its value in the UI.
        /// It is called from the UI input binding for the multi-value limit field in the component's Razor file.
        /// </summary>
        /// <param name="newValue">The new value entered by the user for the multi-value limit.</param>
        /// <param name="modifier">The modifier model whose multi-value limit is being updated.</param>
        private void OnMultiValueLimitChange(int? newValue, ModifierModel modifier)
        {
            if (newValue == null)
                modifier.MultiSelectLimit = default;

            if (newValue == null || !Regex.IsMatch((newValue ?? default).ToString(), AppStrings.AllowedNumericPattern))
                return;

            modifier.MultiSelectLimit = newValue ?? default;
            int currentDefaultCount = modifier.Options.Count(o => o.Default);
            if(currentDefaultCount > newValue)
            {
                modifier.Options.ForEach(option => option.Default = false);
            }
            InvokeAsync(StateHasChanged);
        }

        /// <summary>
        /// Handles the removal of a modifier from the modifier group.
        /// This method is used to trigger the removal logic for a modifier when the user clicks the remove button in the UI.
        /// It is called from the UI action (such as a button click) for removing a modifier in the component's Razor file.
        /// </summary>
        /// <param name="modifier">The modifier model to be removed from the modifier group.</param>
        private void OnClickOfRemove(ModifierModel? modifier)
        {
            if (modifier != null && ModifierGroup != null)
            {
                var tuple = new Tuple<ModifierGroupModel, ModifierModel>(ModifierGroup, modifier);
                OnClickOfRemoveModifier.InvokeAsync(tuple);
            }
        }

        /// <summary>
        /// Handles the addition of a new modifier option to the specified modifier.
        /// This method is called from the UI (typically from a button click) when the user wants to add a new option to a modifier within the modifier group.
        /// </summary>
        /// <param name="modifier">The modifier model to which a new option will be added.</param>
        private void OnClickOfAddOption(ModifierModel modifier)
        {
            if (ModifierGroup != null)
            {
                var tuple = new Tuple<ModifierGroupModel, ModifierModel>(ModifierGroup, modifier);
                OnClickOfAddModifierOption.InvokeAsync(tuple);
            }
        }

        /// <summary>
        /// Handles the selection of a modifier type for a given modifier.
        /// This method is called from the UI when the user selects a different modifier type (e.g., Single, Multi) for a modifier.
        /// It updates the modifier's type, resets default options, and clears the multi-select limit if not applicable.
        /// </summary>
        /// <param name="type">The selected modifier type.</param>
        /// <param name="modifier">The modifier model whose type is being changed.</param>
        private void OnSelectionOfType(ModifierType type, ModifierModel modifier)
        {
            if (modifier.Type == type)
            {
                return;
            }
            modifier.Type = type;
            modifier.Options?.ForEach((option) => 
            {
                option.Default = false;
                option.MaxLength = default;
            });
            if (type != ModifierType.Multi)
            {
                modifier.MultiSelectLimit = default(int);
            }
            InvokeAsync(StateHasChanged);
        }

        public string GetFont14Class()
        {
            return new CssBuilder()
                .AddClass("font-14-weight-400")
                .AddClass(Class).Build();
        }
    }
}
