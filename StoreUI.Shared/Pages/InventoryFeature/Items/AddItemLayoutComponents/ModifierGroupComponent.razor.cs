using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Item;


namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class ModifierGroupComponent
    {

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public string Class { get; set; } = string.Empty;


        /// <summary>
        /// Gets or sets the item inventory data for the component.
        /// </summary>
        /// <param name="ItemData">
        /// This parameter provides the current item's inventory details, including modifier group validation information.
        /// It is used to access and validate modifier groups associated with the item.
        /// </param>
        [Parameter, Required]
        public ItemInventory? ItemData { get; set; }


        /// <summary>
        /// Gets or sets the modifier group model for this component.
        /// </summary>
        /// <param name="ModifierGroup">
        /// This parameter provides the data for the current modifier group being displayed or edited.
        /// It is used to bind and manage the state of a specific modifier group within the item.
        /// </param>
        [Parameter, Required]
        public ModifierGroupModel? ModifierGroup { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when the modifier group model changes.
        /// </summary>
        /// <param name="ModifierGroupChanged">
        /// This parameter is used to notify parent components when the modifier group data is updated.
        /// It enables two-way binding and synchronization of the modifier group state.
        /// </param>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel>? ModifierGroupChanged { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this is the only modifier group left in the list.
        /// </summary>
        /// <param name="IsSingleGroupLeftInList">
        /// This parameter is used to determine if the current modifier group is the last one in the collection.
        /// It can be used to control UI logic, such as disabling the remove action when only one group remains.
        /// </param>
        [Parameter, Required]
        public bool IsSingleGroupLeftInList { get; set; } = true;

        /// <summary>
        /// Gets or sets the callback invoked when a modifier is removed from the modifier group.
        /// </summary>
        /// <param name="OnClickOfRemoveModifier">
        /// This parameter is used to notify the parent component when a modifier is removed from the current modifier group.
        /// It enables the parent to update its state or perform additional logic in response to the removal action.
        /// </param>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel>> OnClickOfRemoveModifier { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when the entire modifier group is removed.
        /// </summary>
        /// <param name="OnClickOfRemoveModifierGroup">
        /// This parameter is used to notify the parent component when the current modifier group is removed.
        /// It allows the parent to update the list of modifier groups and handle any related logic.
        /// </param>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel> OnClickOfRemoveModifierGroup { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a modifier option is removed from a modifier.
        /// </summary>
        /// <param name="OnClickOfRemoveModifierOption">
        /// This parameter is used to notify the parent component when a modifier option is removed from a modifier within the group.
        /// It enables the parent to update its state or perform additional logic in response to the removal of a modifier option.
        /// </param>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel, ModifierOptionModel>> OnClickOfRemoveModifierOption { get; set; }

        [Parameter]
        public bool IsReadOnly { get; set; } = false;

        /// <summary>
        /// Gets or sets the callback invoked when a new modifier option is added to a modifier.
        /// </summary>
        /// <param name="OnClickOfAddModifierOption">
        /// This parameter is used to notify the parent component when a new modifier option is added to a modifier within the group.
        /// It allows the parent to update its state or perform any necessary logic for the addition of a modifier option.
        /// </param>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel>> OnClickOfAddModifierOption { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a new modifier is created within the group.
        /// </summary>
        /// <param name="OnClickOfCreateModifier">
        /// This parameter is used to notify the parent component when a new modifier is created in the current modifier group.
        /// It enables the parent to update its state or perform additional logic in response to the creation of a new modifier.
        /// </param>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel> OnClickOfCreateModifier { get; set; }

        /// <summary>
        /// Gets or sets the validation flags for the modifier group.
        /// </summary>
        /// <remarks>
        /// This field holds the validation state for the current modifier group, including error flags and messages for the group name, description, and its modifiers.
        /// It is used to display validation feedback in the UI and to determine if the modifier group or its modifiers have any validation errors.
        /// </remarks>
        private ModifiersGroupValidationFlag Validations = new();

       /* /// <summary>
        /// Reference to the MudButton used for creating a new modifier.
        /// </summary>
        /// <remarks>
        /// This field is used to programmatically set focus to the "Create Modifier" button after a new modifier is added, improving accessibility and user experience.
        /// </remarks>
        private StoreButton? createModifierButton;*/

        /// <summary>
        /// Handles the removal of the current modifier group from the parent component.
        /// This method is called when the user clicks the remove button for a modifier group in the UI.
        /// </summary>
        private void OnClickOfRemove()
        {
            if (ModifierGroup != null)
            {
                OnClickOfRemoveModifierGroup.InvokeAsync(ModifierGroup);
            }
        }

        /// <summary>
        /// Handles the creation of a new modifier within the current modifier group.
        /// This method is called when the user clicks the create modifier button in the UI.
        /// </summary>
        /// <returns>A task representing the asynchronous operation of creating a modifier and setting focus to the button.</returns>
        private async Task OnClickOfCreate()
        {
            if (ModifierGroup != null)
            {
                await OnClickOfCreateModifier.InvokeAsync(ModifierGroup);
                /*if (createModifierButton != null)
                {
                    await createModifierButton.FocusAsync();
                }*/
            }
        }

        /// <summary>
        /// Updates the validation state for the current modifier group based on the latest parameters.
        /// This method is called automatically by the Blazor framework whenever component parameters are set or updated.
        /// </summary>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (ItemData != null && ItemData.ModifierGroupsValidation != null && ModifierGroup != null)
            {
                Validations = ItemData.ModifierGroupsValidation.FirstOrDefault(group => group.GroupId == ModifierGroup.GroupId) ?? new();
            }
        }
    }
}
