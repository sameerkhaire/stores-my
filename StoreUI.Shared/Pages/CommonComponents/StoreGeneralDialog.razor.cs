using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace StoreUI.Pages.Pages.CommonComponents;

public partial class StoreGeneralDialog
{
    [CascadingParameter] private MudDialogInstance MudDialog { get; set; }

    [Parameter] public string ContentText { get; set; }

    [Parameter] public string PositiveBtnTxt { get; set; }

    [Parameter] public string NegativeBtnTxt { get; set; }

    [Parameter] public Color Color { get; set; }

    [Parameter] public Variant VariantData { get; set; }

    [Parameter] public bool IsShowNegativeButton { get; set; }

    [Parameter] public string DialogTitle { get; set; }

    private void Submit() => MudDialog.Close(DialogResult.Ok(true));

    private void Cancel() => MudDialog.Cancel();

    public static DialogOptions GetDialogOptions()
    {
        return new DialogOptions
        {
            NoHeader = false,
            FullWidth = true,
            CloseButton = false,
            BackdropClick = false,
            CloseOnEscapeKey = false,
            MaxWidth = MaxWidth.Small,
            BackgroundClass = "background-blur-class"
        };
    }

}