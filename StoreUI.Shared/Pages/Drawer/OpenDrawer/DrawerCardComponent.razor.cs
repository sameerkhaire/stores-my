using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Pages.Drawer.OpenDrawer;

public partial class DrawerCardComponent : ComponentBase
{
    private const string DefaultEndIcon =
        "<svg width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" fill=\"none\" xmlns=\"http://www.w3.org/2000/svg\">\n<path d=\"M4 0.375H20C22.002 0.375 23.625 1.99797 23.625 4V20C23.625 22.002 22.002 23.625 20 23.625H4C1.99797 23.625 0.375 22.002 0.375 20V4C0.375 1.99797 1.99797 0.375 4 0.375Z\" stroke=\"#329E91\" stroke-width=\"0.75\"/>\n<path fill-rule=\"evenodd\" clip-rule=\"evenodd\" d=\"M10.1464 8.64645C10.3417 8.45118 10.6583 8.45118 10.8536 8.64645L13.8536 11.6464C14.0488 11.8417 14.0488 12.1583 13.8536 12.3536L10.8536 15.3536C10.6583 15.5488 10.3417 15.5488 10.1464 15.3536C9.95118 15.1583 9.95118 14.8417 10.1464 14.6464L12.7929 12L10.1464 9.35355C9.95118 9.15829 9.95118 8.84171 10.1464 8.64645Z\" fill=\"#329E91\"/>\n</svg>";


    public const string ChevronFilled =
        "<path d=\"M0 4C0 1.79086 1.79086 0 4 0H20C22.2091 0 24 1.79086 24 4V20C24 22.2091 22.2091 24 20 24H4C1.79086 24 0 22.2091 0 20V4Z\" fill=\"#329E91\"/>\n<path fill-rule=\"evenodd\" clip-rule=\"evenodd\" d=\"M10.1464 8.64645C10.3417 8.45118 10.6583 8.45118 10.8536 8.64645L13.8536 11.6464C14.0488 11.8417 14.0488 12.1583 13.8536 12.3536L10.8536 15.3536C10.6583 15.5488 10.3417 15.5488 10.1464 15.3536C9.95118 15.1583 9.95118 14.8417 10.1464 14.6464L12.7929 12L10.1464 9.35355C9.95118 9.15829 9.95118 8.84171 10.1464 8.64645Z\" fill=\"white\"/>";

    #region Properties

    /// <summary>
    /// The title of the drawer section.
    /// </summary>
    [Parameter, Required]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// A brief description of the drawer section.
    /// </summary>
    [Parameter, Required]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Determines whether the drawer section is enabled.
    /// </summary>
    [Parameter]
    public bool IsEnable { get; set; } = true;

    /// <summary>
    /// The icon displayed at the end of the drawer section.
    /// Default: <see cref="DefaultEndIcon"/>
    /// </summary>
    [Parameter]
    public string EndIcon { get; set; } = DefaultEndIcon;

    /// <summary>
    /// An optional label to display extra information in the drawer section.
    /// </summary>
    [Parameter]
    public string ExtraInfoLabel { get; set; } = string.Empty;

    private string DrawerCardClass =>
        new CssBuilder("drawer-card-style")
            .Build();

    #endregion

    #region Events

    /// <summary>
    /// Callback event triggered when the drawer is tapped or clicked.
    /// </summary>
    [Parameter]
    public EventCallback OnClick { get; set; }

    #endregion

    #region Event Commands

    /// <summary>
    /// Handles the click event for the drawer.
    /// Triggers <see cref="OnClick"/> if the drawer section is enabled.
    /// </summary>
    private async Task OnDrawerClick()
    {
        if (IsEnable)
        {
            await OnClick.InvokeAsync();
        }
    }

    #endregion
}