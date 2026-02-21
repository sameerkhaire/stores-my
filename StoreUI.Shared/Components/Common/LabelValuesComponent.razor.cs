using Microsoft.AspNetCore.Components;
using MudBlazor;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Components.Common;

public partial class LabelValuesComponent<TItem>: MudComponentBase
{
    #region Parameters

    /// <summary>
    /// If true, displays the label and value in a row layout.
    /// </summary>
    [Parameter] public bool Row { get; set; }

    /// <summary>
    /// The label text to display.
    /// </summary>
    [Parameter] public string Label { get; set; } = string.Empty;

    /// <summary>
    /// The value text to display.
    /// </summary>
    [Parameter] public List<TItem> Values { get; set; } = new List<TItem>();

    /// <summary>
    /// Optional template for rendering the value.
    /// </summary>
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>
    /// Optional template for rendering the label.
    /// </summary>
    [Parameter] public RenderFragment<string>? LabelTemplate { get; set; }

    private string ContainerClass =>
        new CssBuilder()
            .AddClass(base.Class)
            .ToString();

    #endregion
}