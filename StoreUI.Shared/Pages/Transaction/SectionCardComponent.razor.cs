using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Pages.Transaction;

/// <summary>
/// A component that displays a card section with a title, optional icon, and content.
/// </summary>
public partial class SectionCardComponent : ComponentBase
{
    #region Properties

    /// <summary>
    /// The title displayed at the top of the card.
    /// </summary>
    [Parameter] public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The icon to display at the start of the card title.
    /// </summary>
    [Parameter] public string? StartIcon { get; set; }

    /// <summary>
    /// The content to render inside the card.
    /// </summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Additional CSS classes to apply to the card container.
    /// </summary>
    [Parameter] public string Class { get; set; } = string.Empty;
    
    /// <summary>
    /// Display an empty content message when there is no child content.
    /// </summary>
    [Parameter] public bool ShowEmptyContent { get; set; }

    private string CardClass =>
        new CssBuilder("card-style")
            .AddClass(Class)
            .ToString();

    #endregion
}