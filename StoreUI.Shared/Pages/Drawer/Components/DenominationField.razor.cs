using System.ComponentModel.DataAnnotations;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using StoresUI.Shared.Utils;

namespace StoreUI.Pages.Pages.Drawer.Components;

/// <summary>
/// Represents a field component for managing a single denomination entry.
/// </summary>
public partial class DenominationField : ComponentBase
{
    #region Properties

    /// <summary>
    /// The denomination entry associated with this field.
    /// </summary>
    [Parameter, Required]
    public DenominationEntry? Entry { get; set; }

    /// <summary>
    /// Indicates whether this field is currently focused.
    /// </summary>
    [Parameter]
    public bool IsFocused { get; set; }
    
    private int? Count => Entry?.Count == 0 ? null : Entry?.Count;

    #endregion

    #region Events

    /// <summary>
    /// Event callback triggered when focus changes on this field.
    /// </summary>
    [Parameter]
    public EventCallback OnFocusChanged { get; set; }

    /// <summary>
    /// Event callback triggered when the denomination value changes.
    /// </summary>
    [Parameter]
    public EventCallback<DenominationEntry> OnDenominationValueChanged { get; set; }

    #endregion

    /// <summary>
    /// Formats the total amount for the denomination using currency formatting.
    /// <para>E.x $123.45</para>
    /// </summary>
    /// <returns>A formatted string representing the total value.</returns>
    private string GetFormattedTotal() => Entry!.Total.FormatCurrency();

    /// <summary>
    /// Updates the <see cref="DenominationEntry.Count"/> value and Invokes <see cref="OnDenominationValueChanged"/>.
    /// </summary>
    private async Task OnCountChanged(int? count)
    {
        Entry!.Count = count ?? 0;

        if (OnDenominationValueChanged.HasDelegate)
        {
            await OnDenominationValueChanged.InvokeAsync(Entry);
        }
    }

    /// <summary>
    /// Invokes <see cref="OnFocusChanged"/>.
    /// </summary>
    private async Task ToggleFocusChanged(MouseEventArgs arg)
    {
        if (OnFocusChanged.HasDelegate)
        {
            await OnFocusChanged.InvokeAsync();
        }
    }
}