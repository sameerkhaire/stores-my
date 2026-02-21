using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Pages.Transaction;

/// <summary>
/// A component that displays a label and its corresponding value, with optional templates and styling.
/// </summary>
public partial class LabelValueComponent : ComponentBase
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
    [Parameter] public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Additional CSS classes to apply to the container.
    /// </summary>
    [Parameter] public string Class { get; set; } = string.Empty;

    /// <summary>
    /// Optional template for rendering the value.
    /// </summary>
    [Parameter] public RenderFragment<string>? ValueTemplate { get; set; }    

    /// <summary>
    /// Optional template for rendering the label.
    /// </summary>
    [Parameter] public RenderFragment<string>? LabelTemplate { get; set; }

    private string ContainerClass =>
        new CssBuilder()
            .AddClass(Class)
            .ToString();

    #endregion
}