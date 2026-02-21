using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Common.Utility.Models.Drawer;
using Microsoft.AspNetCore.Components;
using StoreInterface.Models.Drawer;

namespace StoreUI.Pages.Pages.Drawer.CloseDrawer;

public partial class CheckDrawerComponent : ComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the list of checks to be displayed in the check drawer component.
    /// </summary>
    [Parameter, Required]
    public List<CheckDrawerModel> Checks { get; set; } = [];

    /// <summary>
    /// Stores the set of currently selected checks within the component.
    /// Used internally to track selection state.
    /// </summary>
    private HashSet<CheckDrawerModel> _selectedChecks = [];

    /// <summary>
    /// Gets or sets the collection of currently selected checks.
    /// </summary>
    [Parameter]
    public HashSet<CheckDrawerModel> SelectedChecks { get; set; } = [];

    #endregion

    #region Events

    /// <summary>
    /// Occurs when the selection of checks changes.
    /// Invokes the callback with the updated set of selected checks.
    /// </summary>
    [Parameter]
    public EventCallback<HashSet<CheckDrawerModel>> OnCheckSelectionChanged { get; set; }

    #endregion

    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        if (!_selectedChecks.SetEquals(SelectedChecks))
        {
            _selectedChecks = new HashSet<CheckDrawerModel>(SelectedChecks);
        }
    }

    /// <summary>
    /// Formats the check amount using currency formatting.
    /// <para>E.x $123.45</para>
    /// </summary>
    /// <returns>A formatted string representing the amount.</returns>
    private static string GetFormattedAmount(CheckDrawerModel check) =>
        check.Amount.ToString("C", CultureInfo.CreateSpecificCulture("en-US"));

    /// <summary>
    /// Deselects all checks and triggers the <see cref="OnCheckSelectionChanged"/>.
    /// </summary>
    private async Task DeselectAllChecks()
    {
        if (OnCheckSelectionChanged.HasDelegate)
        {
            await OnCheckSelectionChanged.InvokeAsync([]);
        }
    }

    /// <summary>
    /// Returns the CSS class for a check row based on its selection state.
    /// </summary>
    /// <param name="check">The check to evaluate.</param>
    /// <param name="index">The index of the row.</param>
    private string RowClassFunc(CheckDrawerModel check, int index) =>
        _selectedChecks.Contains(check) ? "check-table-row-style selected" : "check-table-row-style";
}