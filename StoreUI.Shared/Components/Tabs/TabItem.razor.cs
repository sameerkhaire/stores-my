using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Components.Tabs;

public partial class TabItem : ComponentBase
{
    #region Properties

    /// <summary>
    /// Determines whether the tab should fit to the width of the container.
    /// </summary>
    [CascadingParameter(Name = "FitToWidth")]
    public bool FitToWidth { get; set; }

    /// <summary>
    /// The parent <see cref="StoreTabs"/> component that this tab belongs to.
    /// </summary>
    [CascadingParameter]
    public StoreTabs? ParentTabs { get; set; }

    /// <summary>
    /// The title displayed on the tab.
    /// </summary>
    [Parameter, Required]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The sub title displayed on the tab.
    /// </summary>
    [Parameter, Required]
    public string SubTitle { get; set; } = string.Empty;

    /// <summary>
    /// The badge data displayed on the tab, such as a count or value.
    /// </summary>
    /// <remarks>
    /// This will only be displayed if <see cref="BadgeTemplate"/> is not provided or <see cref="BadgeData"/> is not empty.
    /// </remarks>
    [Parameter]
    public string BadgeData { get; set; } = string.Empty;

    [Parameter] public RenderFragment? BadgeTemplate { get; set; }

    /// <summary>
    /// CSS class for this tab's badge.
    /// </summary>
    [CascadingParameter]
    private string BadgeClass { get; set; } = string.Empty;

    /// <summary>
    /// The child content to be rendered inside the tab.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public bool IsShowErrorIconOnTab { get; set; } = false;

    /// <summary>
    /// Determines whether a divider should be shown after this tab item.
    /// A divider is shown if this tab is not the last in the parent's TabItems collection.
    /// </summary>
    [Parameter]
    public bool ShowDivider { get; set; } = true;

    /// <summary>
    /// Indicates whether the tab is currently active.
    /// </summary>
    private bool IsActive => ParentTabs?.IsTabActive(this) ?? false;

    /// <summary>
    /// Gets the CSS class for the tab text
    /// </summary>
    private string TextClass =>
        new CssBuilder("tab-text-style")
            .AddClass("active", IsActive)
            .AddClass("error", IsShowErrorIconOnTab)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the tab text
    /// </summary>
    private string SubTextClass =>
        new CssBuilder("tab-sub-text-style")
            .AddClass("font-12-weight-400")
            .ToString();

    /// <summary>
    /// Gets the CSS class for the tab button
    /// </summary>
    private string ButtonClass =>
        new CssBuilder("tab-button-style")
            .AddClass("active", IsActive)
            .ToString();

    /// <summary>
    /// Gets the CSS class for the tab container
    /// </summary>
    private string ContainerClass =>
        new CssBuilder("tab-item-container")
            .AddClass("flexible", FitToWidth)
            .AddClass("scrollable", !FitToWidth)
            .ToString();

    /// <summary>
    /// Gets the final badge class, combining the default and specific classes.
    /// </summary>
    private string ComputedBadgeClass =>
        new CssBuilder("tab-badge-style")
            .AddClass(BadgeClass)
            .Build();

    #endregion

    protected override void OnInitialized()
    {
        ParentTabs?.RegisterTab(this);
    }

    /// <summary>
    /// Handles the click event for the tab and selects it in the parent <see cref="StoreTabs"/> component.
    /// </summary>
    private async Task HandleClick()
    {
        var index = ParentTabs?.TabItems.IndexOf(this) ?? -1;
        if (index != -1 && ParentTabs != null)
        {
            await ParentTabs.SelectTabAsync(index);
        }
    }
}