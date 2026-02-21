using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Pages.CommonComponents.Dialog;

/// <summary>
/// Represents a reusable dialog component for displaying content, headers, and actions with customizable classes.
/// </summary>
public partial class StoreDialog : ComponentBase
{
    #region Properties

    /// <summary>
    /// Gets or sets the content to be rendered in the dialog header.
    /// </summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>
    /// Gets or sets the content to be rendered in the dialog actions section.
    /// </summary>
    [Parameter] public RenderFragment? DialogActions { get; set; }

    /// <summary>
    /// Gets or sets the main content to be rendered in the dialog.
    /// </summary>
    [Parameter] public RenderFragment? DialogContent { get; set; }

    /// <summary>
    /// Gets or sets the CSS class for the dialog container.
    /// </summary>
    [Parameter] public string Class { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the CSS class for the dialog header.
    /// </summary>
    [Parameter] public string HeaderClass { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the CSS class for the dialog actions section.
    /// </summary>
    [Parameter] public string ActionClass { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the CSS class for the dialog content section.
    /// </summary>
    [Parameter] public string ContentClass { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the dialog is in a loading state.
    /// </summary>
    [Parameter] public bool IsLoading { get; set; }

    /// <summary>
    /// Gets the default CSS class for the header section, including any custom classes.
    /// </summary>
    private string HeaderDefaultClass =>
        new CssBuilder("store-dialog-header")
            .AddClass(HeaderClass, !string.IsNullOrEmpty(HeaderClass))
            .ToString();

    /// <summary>
    /// Gets the default CSS class for the content section, including any custom classes.
    /// </summary>
    private string ContentDefaultClass =>
        new CssBuilder("store-dialog-main-content")
            .AddClass(ContentClass, !string.IsNullOrEmpty(ContentClass))
            .ToString();

    /// <summary>
    /// Gets the default CSS class for the actions section, including any custom classes.
    /// </summary>
    private string ActionDefaultClass =>
        new CssBuilder("store-dialog-actions")
            .AddClass(ActionClass, !string.IsNullOrEmpty(ActionClass))
            .ToString();

    #endregion
}