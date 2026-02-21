using Microsoft.AspNetCore.Components;

namespace StoreUI.Pages.Pages.Drawer.Tabs;

public partial class AppTabs : ComponentBase
{
    #region Properties

    /// <summary>
    /// Determines whether the tabs should fit to the width of the container.
    /// </summary>
    [Parameter]
    public bool FitToWidth { get; set; } = true;
    
    /// <summary>
    /// Indicates whether the content of inactive tabs should remain rendered in memory when switching between tabs.
    /// </summary>
    [Parameter]
    public bool KeepTabsAlive { get; set; }
    
    /// <summary>
    /// If <see cref="KeepTabsAlive"/> is true, render all panels;
    /// otherwise render only the active one.
    /// </summary>
    protected IEnumerable<TabItem> PanelsToRender =>
        KeepTabsAlive
            ? TabItems
            : TabItems.Skip(SelectedTabIndex).Take(1);

    /// <summary>
    /// The child content to be rendered inside the tabs.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// A list of all registered tab items.
    /// </summary>
    internal List<TabItem> TabItems { get; private set; } = [];

    /// <summary>
    /// The index of the currently selected tab.
    /// </summary>
    private int SelectedTabIndex { get; set; } = 0;

    #endregion

    /// <summary>
    /// Registers a new tab item to the list of tabs.
    /// </summary>
    /// <param name="tabItem">The tab item to register.</param>
    internal void RegisterTab(TabItem tabItem)
    {
        if (TabItems.Contains(tabItem))
            return;

        TabItems.Add(tabItem);
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Selects a tab by its index and updates the UI.
    /// </summary>
    /// <param name="index">The index of the tab to select.</param>
    internal void SelectTab(int index)
    {
        if (index < 0 || index >= TabItems.Count)
            return;

        SelectedTabIndex = index;
        _ = InvokeAsync(StateHasChanged);
    }

    /// <summary>
    /// Checks if a given tab item is currently active.
    /// </summary>
    /// <param name="tabItem">The tab item to check.</param>
    /// <returns>True if the tab item is active; otherwise, false.</returns>
    internal bool IsTabActive(TabItem tabItem) => 
        TabItems.IndexOf(tabItem) == SelectedTabIndex;
}