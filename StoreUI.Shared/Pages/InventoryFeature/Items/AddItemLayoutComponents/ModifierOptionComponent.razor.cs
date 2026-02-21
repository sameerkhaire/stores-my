using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreInterface.Models.Item;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class ModifierOptionComponent
    {

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public string Class { get; set; } = string.Empty;
        /// <summary>
        /// Gets or sets the item inventory data for the current item.
        /// Used to provide context and validation information for modifier groups and options.
        /// </summary>
        [Parameter, Required]
        public ItemInventory? ItemData { get; set; }

        /// <summary>
        /// Gets or sets the modifier group model.
        /// Used to identify and manage the group of modifiers to which the current modifier belongs.
        /// </summary>
        [Parameter, Required]
        public ModifierGroupModel? ModifierGroup { get; set; }

        /// <summary>
        /// Gets or sets the modifier model.
        /// Used to represent and manage the specific modifier and its options within the group.
        /// </summary>
        [Parameter, Required]
        public ModifierModel? Modifier { get; set; }

        /// <summary>
        /// Gets or sets the event callback for when the modifier is changed.
        /// Used to notify parent components when the modifier's state or data is updated.
        /// </summary>
        [Parameter, Required]
        public EventCallback<ModifierModel>? ModifierChanged { get; set; }

        /// <summary>
        /// Gets or sets the event callback for when a modifier option is removed.
        /// Used to notify parent components when a specific modifier option is deleted from the group.
        /// </summary>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel, ModifierOptionModel>> OnClickOfRemoveModifierOption { get; set; }

        /// <summary>
        /// Stores the validation flags for each modifier option.
        /// </summary>
        /// <remarks>
        /// This field holds a list of <see cref="OptionsValidationFlag"/> objects, each representing the validation state for a modifier option.
        /// It is used to track and display validation errors for option names and amounts in the UI.
        /// </remarks>
        private List<OptionsValidationFlag> Validations = new();

        // Store UI value for each option (use string key, since OptionId is likely string)
        private Dictionary<string, string> priceInputs = new();

        /// <summary>
        /// Gets or sets the CSS class for the delete icon button.
        /// </summary>
        /// <remarks>
        /// This property uses <see cref="CssBuilder"/> to compose a set of CSS classes for styling the delete icon button.
        /// The resulting class string is applied to the delete button in the UI to ensure consistent appearance and alignment.
        /// </remarks>
        private string DeleteIconButtonClass => new CssBuilder()
            .AddClass("error-red-enabled-button")
            .AddClass("align-self-start")
            .AddClass("d-flex")
            .AddClass("flex-wrap")
            .AddClass("mt-6")
            .ToString();

        /// <summary>
        /// Handles parameter updates for the component, including validation state and price input initialization.
        /// Called automatically by the Blazor framework when component parameters are set or updated.
        /// </summary>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (ItemData != null && ItemData.ModifierGroupsValidation != null && ModifierGroup != null)
            {
                var groupDetails = ItemData.ModifierGroupsValidation.FirstOrDefault(group => group.GroupId == ModifierGroup.GroupId) ?? new();
                var modifierDetails = groupDetails.modifiersValidationFlags.FirstOrDefault(modifier => modifier.ModifierId == Modifier.ModifierId) ?? new();
                Validations = modifierDetails.optionsValidationFlags;
            }
            // Initialize priceInputs for each option
            if (Modifier?.Options != null)
            {
                foreach (var option in Modifier.Options)
                {
                    if (!priceInputs.ContainsKey(option.OptionId))
                        priceInputs[option.OptionId] = option.Price == 0 ? string.Empty : option.Price.ToString("F2");
                }
            }
        }

        /// <summary>
        /// Handles the click event for deleting a modifier option.
        /// Called from the UI when the delete button for a modifier option is clicked.
        /// </summary>
        /// <param name="option">The modifier option to be deleted.</param>
        private void OnClickOfDeleteButton(ModifierOptionModel option)
        {
            if (ModifierGroup != null && Modifier != null)
            {
                var tuple = new Tuple<ModifierGroupModel, ModifierModel, ModifierOptionModel>(ModifierGroup, Modifier, option);
                OnClickOfRemoveModifierOption.InvokeAsync(tuple);
            }
        }

        /// <summary>
        /// Handles the switch change event for a modifier option, updating its default state based on the modifier type.
        /// Called from the UI when the default switch for a modifier option is toggled.
        /// </summary>
        /// <param name="value">The new value of the switch (true if selected, false otherwise).</param>
        /// <param name="option">The modifier option whose switch was changed.</param>
        private void OnSwitchChangeForOption(bool value, ModifierOptionModel option)
        {
            switch (Modifier.Type)
            {
                case StoreInterface.Enums.ModifierType.Single:
                    OnSwitchChangeWithModifierTypeSingle(value, option);
                    break;
                case StoreInterface.Enums.ModifierType.Multi: 
                    OnSwitchChangeWithModifierTypeMulti(value, option);
                    break;
                case StoreInterface.Enums.ModifierType.Text:
                    break;
            }
        }

        /// <summary>
        /// Updates the default state for a modifier option when the modifier type is Single.
        /// Called internally by OnSwitchChangeForOption when the modifier type is Single.
        /// </summary>
        /// <param name="value">The new value of the switch (true if selected, false otherwise).</param>
        /// <param name="option">The modifier option whose default state is being updated.</param>
        private void OnSwitchChangeWithModifierTypeSingle(bool value, ModifierOptionModel option)
        {
            if (option.Default == false)
            {
                Modifier?.Options?.ForEach((data) => data.Default = false);
            }
            option.Default = value;
        }
        /// <summary>
        /// Updates the default state for a modifier option when the modifier type is Multi.
        /// Called internally by OnSwitchChangeForOption when the modifier type is Multi.
        /// 
        /// This method will restrict if limit of already selected options matches to the multi
        /// select Limit.
        /// </summary>
        /// <param name="value">The new value of the switch (true if selected, false otherwise).</param>
        /// <param name="option">The modifier option whose default state is being updated.</param>
        private void OnSwitchChangeWithModifierTypeMulti(bool value, ModifierOptionModel option)
        {
            if (Modifier?.Options == null)
                return;

            int currentDefaultCount = Modifier.Options.Count(o => o.Default);
            if (value)
            {
                if (Modifier.MultiSelectLimit > 0 && currentDefaultCount >= Modifier.MultiSelectLimit)
                {   
                    return;
                }
            }
            option.Default = value;
        }

        /// <summary>
        /// Returns the CSS style string for the field width based on the modifier type.
        /// Called from the UI to determine the style of the input field.
        /// </summary>
        /// <returns>A string representing the CSS style for the field width.</returns>
        private string GetFieldStyle()
        {
            return Modifier?.Type == StoreInterface.Enums.ModifierType.Text ? "width: 30%" : "width: 45%";
        }

        /// <summary>
        /// Handles the change event for the price of a modifier option, updating its value.
        /// Called from the UI when the price input for a modifier option is changed.
        /// </summary>
        /// <param name="value">The new price value entered by the user.</param>
        /// <param name="option">The modifier option whose price is being updated.</param>
        private void OnChangeOfPrice(decimal value, ModifierOptionModel option)
        {
            option.Price = value;
        }

        private void OnTextCharacterLimitChange(int? newValue, ModifierOptionModel option)
        {
            if (newValue == null)
                option.MaxLength = default;

            if (newValue == null || !Regex.IsMatch((newValue ?? default).ToString(), AppStrings.AllowedNumericPattern))
                return;

            option.MaxLength = newValue ?? default;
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
