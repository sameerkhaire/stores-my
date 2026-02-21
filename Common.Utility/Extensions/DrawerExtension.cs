using System.Text.RegularExpressions;
using StoreInterface.Enums;

namespace Common.Utility.Extensions;

public static class DrawerExtension
{
    private static readonly Regex PascalSplit = new(@"(?<!^)([A-Z])", RegexOptions.Compiled);

    public static string ToPascalSplit(this PaymentMethodType type)
    {
        var raw = type.ToString();
        return PascalSplit.Replace(raw, " $1");
    }

    public static string ToPascalSplit(this string value) =>
        PascalSplit.Replace(value, " $1");
}