using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace StoreUI.Pages.Pages.Drawer.Tabs;

public partial class TabItem : ComponentBase
{
    #region Properties

    /// <summary>
    /// Determines whether the tab should fit to the width of the container.
    /// </summary>
    [CascadingParameter(Name = "FitToWidth")]
    public bool FitToWidth { get; set; }

    /// <summary>
    /// The parent <see cref="AppTabs"/> component that this tab belongs to.
    /// </summary>
    [CascadingParameter]
    public AppTabs? ParentTabs { get; set; }

    /// <summary>
    /// The text displayed on the tab.
    /// </summary>
    [Parameter, Required]
    public string Text { get; set; } = string.Empty;

    /// <summary>
    /// The badge data displayed on the tab, such as a count or value.
    /// </summary>
    [Parameter]
    public string BadgeData { get; set; } = string.Empty;

    /// <summary>
    /// The child content to be rendered inside the tab.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// Indicates whether the tab is currently active.
    /// </summary>
    private bool IsActive => ParentTabs?.IsTabActive(this) ?? false;

    #endregion

    protected override void OnInitialized()
    {
        ParentTabs?.RegisterTab(this);
    }

    /// <summary>
    /// Handles the click event for the tab and selects it in the parent <see cref="AppTabs"/> component.
    /// </summary>
    private void HandleClick()
    {
        var index = ParentTabs?.TabItems.IndexOf(this) ?? -1;
        if (index != -1)
        {
            ParentTabs?.SelectTab(index);
        }
    }
}