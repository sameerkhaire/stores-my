using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Transaction;

/// <summary>
/// Represents a label-value pair item for display in a section.
/// </summary>
public class SectionItem
{
    /// <summary>
    /// Gets or sets the label text of the item.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the value text of the item.
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether a divider should be shown after this item.
    /// </summary>
    public bool IsDividerAfter { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes or inline style to apply to the label element.
    /// Use this to customize appearance of the label for this item.
    /// </summary>
    public string LabelStyle { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets additional CSS classes or inline style to apply to the value element.
    /// Use this to customize appearance of the value for this item.
    /// </summary>
    public string ValueStyle { get; set; } = string.Empty;
}

/// <summary>
/// A Blazor component that displays a section of label-value pairs, optionally divided into columns.
/// </summary>
public partial class LabelValueSection : ComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the list of items to display in the section.
    /// </summary>
    [Parameter]
    public List<SectionItem> Items { get; set; } = [];

    /// <summary>
    /// Gets or sets additional CSS classes to apply to the section container.
    /// </summary>
    [Parameter]
    public string Class { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of columns to display in the section.
    /// </summary>
    /// <remarks>
    /// The number of columns should be a divisor of <c>12</c> for proper layout.
    /// </remarks>
    [Parameter]
    public int Columns { get; set; } = 1;

    /// <summary>
    /// Gets or sets a fragment to render after the section content.
    /// </summary>
    [Parameter]
    public RenderFragment? AfterContent { get; set; }

    #endregion
}