using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;
using StoreInterface.Enums;

namespace StoreUI.Pages.Pages.Authentication.TwoFactor;

public partial class TwoFactorMethodCardComponent
{

    #region Parameters

    [Parameter, EditorRequired]
    public TwoFactorAuthSources AuthSource { get; set; }

    [Parameter]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string Description { get; set; } = string.Empty;

    [Parameter]
    public string SubDescription { get; set; } = string.Empty;

    [Parameter]
    public string Icon { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<TwoFactorAuthSources> OnClick { get; set; }

    [Parameter]
    public bool Active { get; set; }

    [Parameter]
    public string Class { get; set; } = string.Empty;

    [Parameter]
    public string EndIcon { get; set; } = string.Empty;

    #endregion

    #region Properties

    private string InnerIconContainerClass =>
        new CssBuilder("method-icon-container")
            .AddClass("active", Active)
            .ToString();

    private string InnerContainerClass =>
        new CssBuilder("method-card-container")
            .AddClass("active", Active)
            .AddClass(Class)
            .ToString();

    private string InnerIconClass =>
    new CssBuilder("method-icon")
        .AddClass("active", Active)
        .AddClass(Class)
        .ToString();

    #endregion

    private async Task OnMethodSelect()
    {
        if (OnClick.HasDelegate)
            await OnClick.InvokeAsync(AuthSource);
    }
}
