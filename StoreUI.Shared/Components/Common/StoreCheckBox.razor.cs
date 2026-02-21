using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace StoreUI.Pages.Components.Common
{
    //Kept the seperate component cs for possible future use....
    public partial class StoreCheckBox
    {
        /// <summary>
        /// Gets or sets the CSS class applied to the checkbox component.
        /// Use this parameter to customize the styling of the checkbox container.
        /// </summary>
        [Parameter]
        public string Class { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the CSS class applied to the checkbox label text.
        /// Use this parameter to customize the styling of the label text.
        /// </summary>
        [Parameter]
        public string TextClass { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display text for the checkbox label.
        /// Use this parameter to specify the label shown next to the checkbox.
        /// </summary>
        [Parameter]
        public string Text { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the selection state of the checkbox.
        /// Use this parameter to control whether the checkbox is checked or unchecked.
        /// </summary>
        [Parameter]
        public bool Selection { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether the checkbox is disabled.
        /// Use this parameter to prevent user interaction with the checkbox.
        /// When set to <c>true</c>, the checkbox cannot be toggled by the user.
        /// </summary>
        [Parameter]
        public bool Disabled { get; set; } = false;

        /// <summary>
        /// Gets or sets the callback invoked when the selection state changes.
        /// Use this parameter to handle checkbox state changes in the parent component.
        /// </summary>
        [Parameter]
        public EventCallback<bool> SelectionChanged { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the checkbox supports tri-state 
        /// (checked, unchecked, indeterminate).
        /// Use this parameter to enable or disable tri-state behavior.
        /// </summary>
        [Parameter]
        public bool TriState { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether the checkbox should use a dense layout.
        /// Use this parameter to reduce the spacing and size of the checkbox for compact UI.
        /// </summary>
        [Parameter]
        public bool Dense { get; set; } = false;

        /// <summary>
        /// Gets or sets the color of the checkbox when checked.
        /// Use this parameter to customize the checked state color.
        /// </summary>
        [Parameter]
        public MudBlazor.Color Color { get; set; } = MudBlazor.Color.Secondary;

        /// <summary>
        /// Gets or sets the color of the checkbox when unchecked.
        /// Use this parameter to customize the unchecked state color.
        /// </summary>
        [Parameter]
        public MudBlazor.Color UncheckedColor { get; set; } = MudBlazor.Color.Primary;

        /// <summary>
        /// Gets or sets the size of the checkbox.
        /// Use this parameter to adjust the visual size of the checkbox.
        /// </summary>
        [Parameter]
        public MudBlazor.Size Size { get; set; } = MudBlazor.Size.Medium;

        /// <summary>
        /// Gets or sets the spacing between the checkbox and its label text.
        /// Use this parameter to adjust the horizontal space for layout customization.
        /// </summary>
        [Parameter]
        public int Spacing { get; set; } = 0;

        /// <summary>
        /// Area label for the checkbox for accessibility purposes.
        /// </summary>
        [Parameter, EditorRequired]
        public string AriaLabel { get; set; }

        [Parameter]
        public AlignItems AlignItem { get; set; } = AlignItems.Center;
    }
}
