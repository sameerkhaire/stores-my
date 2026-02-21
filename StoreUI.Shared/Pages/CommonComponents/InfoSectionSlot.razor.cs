using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoresUI.Shared.Resources;

namespace StoreUI.Pages.Pages.CommonComponents;

public partial class InfoSectionSlot : ComponentBase
{
    
    #region Parameters

    /// <summary>
    /// The title of the info section.
    /// </summary>
    [Parameter]
    public string Title { get; set; } = string.Empty;
    
    /// <summary>
    /// 
    /// </summary>
    [Parameter]
    public string TitleIcon { get; set; } = AppIcons.Outlined.AlertCircle;

    /// <summary>
    /// The content to be displayed in the info section.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }
    
    [Parameter]
    public string Class { get; set; } = string.Empty;
    
    [Parameter]
    public string SectionClass { get; set; } = string.Empty;

    #endregion

    #region Private Properties

    private string InnerSlotClass =>
        new CssBuilder("slot-container")
            .AddClass(Class)
            .ToString();
    
    private string InnerSectionClass =>
        new CssBuilder("info-section-body")
            .AddClass(SectionClass)
            .ToString();

    #endregion
}