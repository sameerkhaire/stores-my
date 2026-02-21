using MudBlazor;

namespace StoreUI.Pages.Resources;

public class StoreTheme: MudTheme
{
    public StoreTheme()
    {
        ZIndex = StoreZIndex;
        Shadows = StoreShadows;
        PseudoCss = StorePseudoCss;
        Typography = StoreTypography;
        PaletteDark = StoreDarkPalette;
        PaletteLight = StoreLightPalette;
        LayoutProperties = StoreLayoutProperties;
    }

    private static ZIndex StoreZIndex => new()
    {
    };

    private static Shadow StoreShadows => new()
    {
    };

    private static PseudoCss StorePseudoCss => new()
    {
    };

    private static Typography StoreTypography => new()
    {
        Default = new Default()
        {
            FontSize = "1rem",
            FontFamily = ["Nunito Sans", "Nunito"],
        },
        H5 = new H5
        {
            FontWeight = 700,
        },
        Button = new Button
        {
            FontWeight = 700,
            LineHeight = 1.4286,
            FontSize = "0.875rem",
            TextTransform = "capitalize",
            FontFamily = ["Nunito Sans", "Nunito"],
        }
    };

    private static PaletteDark StoreDarkPalette => new()
    {
    };

    private static PaletteLight StoreLightPalette => new()
    {
        Black = StoreColors.Black,
        White = StoreColors.White,

        Primary = StoreColors.Primary,
        PrimaryContrastText = StoreColors.PrimaryContrastText,

        Secondary = StoreColors.Secondary,
        SecondaryContrastText = StoreColors.SecondaryContrastText,

        Tertiary = StoreColors.Tertiary,
        TertiaryContrastText = StoreColors.TertiaryContrastText,

        Info = StoreColors.Info,
        InfoContrastText = StoreColors.InfoContrastText,

        Success = StoreColors.Success,
        SuccessContrastText = StoreColors.SuccessContrastText,

        Warning = StoreColors.Warning,
        WarningContrastText = StoreColors.WarningContrastText,

        Error = StoreColors.Error,
        ErrorContrastText = StoreColors.ErrorContrastText,

        Dark = StoreColors.Dark,
        DarkContrastText = StoreColors.DarkContrastText,

        TextPrimary = StoreColors.TextPrimary,
        TextSecondary = StoreColors.TextSecondary,
        TextDisabled = StoreColors.TextDisabled,

        //ActionDefault = StoreColors.Primary,
        ActionDisabled = StoreColors.ActionDisabled,
        ActionDisabledBackground = StoreColors.ActionDisabledBackground,

        Background = StoreColors.Background,
        //BackgroundGray = StoreColors.BackgroundGrey,

        //Surface = StoreColors.Surface,

        DrawerBackground = StoreColors.DrawerBackground,
        DrawerText = StoreColors.DrawerText,
        //DrawerIcon = StoreColors.DrawerIcon,

        AppbarBackground = StoreColors.AppbarBackground,
        //AppbarText = StoreColors.AppbarText,

        //LinesDefault = StoreColors.LinesDefault,
        //LinesInputs = StoreColors.LinesInputs,

        //TableLines = StoreColors.TableLines,
        //TableStriped = StoreColors.TableStriped,
        //TableHover = StoreColors.TableHover,

        //Divider = StoreColors.Divider,
        //DividerLight = StoreColors.DividerLight,

        PrimaryDarken = StoreColors.PrimaryDarken,
        PrimaryLighten = StoreColors.PrimaryLighten,

        SecondaryDarken = StoreColors.SecondaryDarken,
        SecondaryLighten = StoreColors.SecondaryLighten,

        TertiaryDarken = StoreColors.TertiaryDarken,
        TertiaryLighten = StoreColors.TertiaryLighten,

        InfoDarken = StoreColors.InfoDarken,
        InfoLighten = StoreColors.InfoLighten,

        SuccessDarken = StoreColors.SuccessDarken,
        SuccessLighten = StoreColors.SuccessLighten,

        WarningDarken = StoreColors.WarningDarken,
        WarningLighten = StoreColors.WarningLighten,

        ErrorDarken = StoreColors.ErrorDarken,
        ErrorLighten = StoreColors.ErrorLighten,

        DarkDarken = StoreColors.DarkDarken,
        DarkLighten = StoreColors.DarkLighten,

        HoverOpacity = StoreOpacity.HoverOpacity,
        RippleOpacity = StoreOpacity.RippleOpacity,
        RippleOpacitySecondary = StoreOpacity.RippleOpacitySecondary,

        GrayDefault = StoreColors.GrayDefault,
        GrayLight = StoreColors.GrayLight,
        GrayLighter = StoreColors.GrayLighter,
        GrayDark = StoreColors.GrayDark,
        GrayDarker = StoreColors.GrayDarker,

        OverlayDark = StoreColors.OverlayDark,
        OverlayLight = StoreColors.OverlayLight,       
    };

    private static LayoutProperties StoreLayoutProperties => new()
    {
        DrawerWidthLeft = "300px",
        DrawerWidthRight = "300px",
        DefaultBorderRadius = "4px",
    };
}
