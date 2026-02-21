using MudBlazor;
using MudBlazor.Utilities;

namespace StoreUI.Pages.Resources;

public static class StoreOpacity
{
    public static double HoverOpacity { get; set; } = 0.06;
    public static double RippleOpacity { get; set; } = 0.1;
    public static double RippleOpacitySecondary { get; set; } = 0.2;
}

public static class StoreColors
{
// Plain Colors
    public const string White = "#FFFFFF";
    public const string Black = "#000000";

    // Text Colors
    public const string TextWhite = White;
    public const string TextPrimary = "#181B1D";
    public const string TextSecondary = "#1F2830";
    public const string TextDisabled = "#5E77913D";

    // Primary Color and it's variants
    public const string Primary = "#287F74";
    public const string PrimaryDarken = "#1E5F57";
    public const string PrimaryLighten = "#EDF9F8";
    public const string PrimaryContrastText = White;

    // Secondary Color and it's variants
    public const string Secondary = "#1F2830";
    public const string SecondaryDarken = "#13181D";
    public const string SecondaryLighten = "#F0F3F5";
    public const string SecondaryContrastText = TextWhite;

    // Tertiary Color and it's variants
    public const string Tertiary = "#E4E6E9";
    public const string TertiaryDarken = "#DCDFE2";
    public const string TertiaryLighten = "#F3F4F5";
    public const string TertiaryContrastText = TextPrimary;

    // Warning Color and it's variants
    public const string Warning = "#6D5210";
    public const string WarningDarken = "#49370B";
    public const string WarningLighten = "#FEF5F0";
    public const string WarningContrastText = White;

    // Info Color and it's variants
    public const string Info = "#516D93";
    public const string InfoDarken = "#3C516E";
    public const string InfoLighten = "#F3F7FC";
    public const string InfoContrastText = White;

    // Error Color and it's variants
    public const string Error = "#B42318";
    public const string ErrorDarken = "#9A0E0E";
    public const string ErrorLighten = "#FCECEB";
    public const string ErrorContrastText = White;

    // Success Color and it's variants
    public const string Success = "#4E6E49";
    public const string SuccessDarken = "#344A31";
    public const string SuccessLighten = "#F6FCF5";
    public const string SuccessContrastText = White;

    // Dark Color and it's variants
    public const string Dark = "#191D22";
    public const string DarkDarken = "#13181D";
    public const string DarkLighten = "#F0F3F5";
    public const string DarkContrastText = White;

    // Appbar background color
    public const string AppbarBackground = "#424449";

    // Background color
    public const string Background = "#FFFFFF";

    // Drawer Colors
    public const string DrawerBackground = White;
    public const string DrawerText = "rgba(0, 0, 0, 0.7)";

    // Action Disabled Colors
    public const string ActionDisabled = "#A6A8A6";
    public const string ActionDisabledBackground = "#F4F7F5";

    public static string GrayDefault { get; set; } = Colors.Gray.Default;
    public static string GrayLight { get; set; } = Colors.Gray.Lighten1;
    public static string GrayLighter { get; set; } = Colors.Gray.Lighten2;
    public static string GrayDark { get; set; } = Colors.Gray.Darken1;
    public static string GrayDarker { get; set; } = Colors.Gray.Darken2;
    public static string OverlayDark { get; set; } = new MudColor("#212121").SetAlpha(0.5).ToString(MudColorOutputFormats.RGBA);
    public static string OverlayLight { get; set; } = new MudColor(Colors.Shades.White).SetAlpha(0.5).ToString(MudColorOutputFormats.RGBA);
}
