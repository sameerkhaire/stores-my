using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.Inventory.Item;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using Nextended.Core.Extensions;
using StoreInterface.Models.Item;
using MudBlazor;
using StoreUI.Pages.Components.Common;

namespace StoreUI.Pages.Pages.InventoryFeature.Items.AddItemLayoutComponents
{
    public partial class ModifiersTabLayout
    {
        /// <summary>
        /// Gets or sets the item inventory data for the current item.
        /// This parameter is used to provide the item and its associated modifier groups and options to the component.
        /// </summary>
        [Parameter, Required]
        public ItemInventory? ItemData { get; set; }

        [Parameter]
        public bool Disabled { get; set; }

        [Parameter]
        public string Class { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the callback invoked when the item inventory data changes.
        /// This parameter is used to notify the parent component when the item data is updated within this component.
        /// </summary>
        [Parameter, Required]
        public EventCallback<ItemInventory>? ItemDataChanged { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a modifier is removed from a modifier group.
        /// This parameter is used to handle the removal of a specific modifier from a group in the item.
        /// </summary>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel>> OnClickOfRemoveModifier { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a modifier group is removed.
        /// This parameter is used to handle the removal of an entire modifier group from the item.
        /// </summary>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel> OnClickOfRemoveModifierGroup { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a modifier option is removed from a modifier.
        /// This parameter is used to handle the removal of a specific option from a modifier within a group.
        /// </summary>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel, ModifierOptionModel>> OnClickOfRemoveModifierOption { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a new modifier group is added.
        /// This parameter is used to handle the addition of a new modifier group to the item.
        /// </summary>
        [Parameter, Required]
        public EventCallback OnClickOfAddModifierGroup { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a new modifier option is added to a modifier.
        /// This parameter is used to handle the addition of a new option to a specific modifier within a group.
        /// </summary>
        [Parameter, Required]
        public EventCallback<Tuple<ModifierGroupModel, ModifierModel>> OnClickOfAddModifierOption { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a new modifier is created within a modifier group.
        /// This parameter is used to handle the creation of a new modifier in a specific group.
        /// </summary>
        [Parameter, Required]
        public EventCallback<ModifierGroupModel> OnClickOfCreateModifier { get; set; }

        /// <summary>
        /// Indicates whether the list of modifier groups is not empty.
        /// This parameter is used to control UI logic, such as showing or hiding elements based on the presence of modifier groups.
        /// </summary>
        private bool IsListNotEmpty = true;

        /// <summary>
        /// Reference to the MudButton used for adding a modifier group.
        /// This parameter allows programmatic access to the button instance, such as focusing or triggering actions from code.
        /// </summary>
        private StoreButton? addModifierGroupButton;

        /// <summary>
        /// Gets the CSS class string for positioning the title header button.
        /// This property is used to apply multiple CSS classes that control the layout and alignment
        /// of the title header button in the UI, ensuring it is justified to the end, centered along the cross axis,
        /// displayed as a flex container, and supports wrapping.
        /// </summary>
        private string TitleHeaderButtonPositionClass =>
            new CssBuilder()
                .AddClass("justify-content-end")
                .AddClass("align-content-center")
                .AddClass("d-flex")
                .AddClass("flex-wrap")
                .ToString();

        /// <summary>
        /// Gets the CSS class string for styling the border of a button.
        /// This property is used to apply a set of CSS classes that style the button with a neutral green border,
        /// horizontal padding, flex display, wrapping, and vertical alignment of its content.
        /// </summary>
        private string BorderButtonStyledClass =>
            new CssBuilder()
                .AddClass("neutral-green-border-enabled-button")
                .AddClass("px-4")
                .AddClass("d-flex")
                .AddClass("flex-wrap")
                .AddClass("align-items-center")
                .ToString();

        /// <summary>
        /// Handles the click event for adding a new modifier group.
        /// This method is used to trigger the addition of a new modifier group to the item.
        /// It is called from the UI when the user clicks the "Add Modifier Group" button.
        /// </summary>
        private void OnClickOfAddModifier()
        {
            OnClickOfAddModifierGroup.InvokeAsync();
        }

        /// <summary>
        /// Called by the Blazor framework when component parameters are set.
        /// This method is used to update the IsListNotEmpty flag based on the current ItemData.
        /// It is called automatically by the Blazor component lifecycle whenever parameters are set or updated.
        /// </summary>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            IsListNotEmpty = ItemData?.ModifierGroups != null && ItemData.ModifierGroups.Count > 0;
        }
    }
}
