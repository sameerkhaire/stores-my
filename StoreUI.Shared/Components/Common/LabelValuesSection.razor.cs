using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace StoreUI.Pages.Components.Common;

/// <summary>
/// Represents a label and its associated values for display in the section.
/// </summary>
/// <typeparam name="T">The type of the value items.</typeparam>
public class SectionItems<T>
{
    /// <summary>
    /// The label text of the item.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// The value text(s) of the item.
    /// </summary>
    public List<T> Values { get; set; } = new List<T>();
}

/// <summary>
/// A generic Blazor component for displaying a section of labeled values in a grid layout.
/// Supports custom templates for labels and values, and configurable column count.
/// </summary>
/// <typeparam name="TItem">The type of the value items to display.</typeparam>
public partial class LabelValuesSection<TItem> : MudComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the number of columns to display in the section.
    /// The value should be a divisor of 12 for proper grid layout.
    /// </summary>
    /// <remarks>
    /// Make sure the number of columns are divisible by <c>12</c>
    /// </remarks>
    [Parameter] public int Columns { get; set; } = 1;

    /// <summary>
    /// The list of items to display in the section.
    /// Each item contains a label and a list of values.
    /// </summary>
    [Parameter] public List<SectionItems<TItem>> Items { get; set; } = new();

    /// <summary>
    /// Optional template for rendering the value.
    /// </summary>
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>
    /// Optional template for rendering the label.
    /// </summary>
    [Parameter] public RenderFragment<string>? LabelTemplate { get; set; }

    /// <summary>
    /// Gets or sets a fragment to render after the section content.
    /// </summary>
    [Parameter] public RenderFragment? AfterContent { get; set; }

    #endregion
}