using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Pages.CommonComponents.DashboardLayout.ItemModifiers
{
    public enum ModifierType { Single, Multi, Textbox }

    public sealed class ItemDto
    {
        public string ItemId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }

        public List<ModifierSectionDto> Sections { get; set; } = new();
    }

    public sealed class ModifierSectionDto
    {
        public string? SectionId { get; set; }
        public string? Name { get; set; }          
        public string? Description { get; set; }   
        public List<ModifierGroupDto> Groups { get; set; } = new();
    }

    // Inner groups (API: modifierGroups[].modifiers[])
    public sealed class ModifierGroupDto
    {
        public string GroupId { get; set; } = string.Empty;  
        public string Name { get; set; } = string.Empty;   
        public string? Description { get; set; }           
        public ModifierType Type { get; set; }
        public bool Required { get; set; }
        public int? SelectionLimit { get; set; }          
        public List<ModifierOptionDto> Options { get; set; } = new();
    }

    public sealed class ModifierOptionDto
    {
        public string OptionId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public decimal PriceImpact { get; set; }
        public bool IsDefault { get; set; }
        public int? MaxLength { get; set; }
    }

    public sealed class SelectionDto
    {
        public string GroupId { get; set; } = string.Empty;
        public ModifierType Type { get; set; }
        public List<string>? OptionIds { get; set; }    
        public List<TextEntry>? TextEntries { get; set; }
    }

    public sealed class TextEntry
    {
        public string OptionId { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public static class MoneyFmt
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Formats a price impact with the sign before the currency symbol.
        /// Examples: -1.5 -> "-$1.50", 2 -> "$2.00", 0 -> "$0.00"
        /// </summary>
        public static string ShowImpact(decimal impact)
        {
            if (impact == 0m) return "$0.00";
            var abs = Math.Abs(impact).ToString("0.00", Inv);
            return impact < 0 ? "-$" + abs : "$" + abs;
        }

        // (Optional) If you use a general money formatter elsewhere:
        public static string Show(decimal amount)
        {
            if (amount == 0m) return "$0.00";
            var abs = Math.Abs(amount).ToString("0.00", Inv);
            return amount < 0 ? "-$" + abs : "$" + abs;
        }
    }

    // Price = (variant/base) + sum(selected impacts); text counts only if non-empty
    public static class PriceCalculator
    {
        public static decimal UnitPrice(ItemDto item, IReadOnlyList<SelectionDto> selections, decimal? variantPriceOverride = null)
        {
            var basePrice = variantPriceOverride ?? item.BasePrice;
            var groups = item.Sections.SelectMany(s => s.Groups).ToList();

            decimal sum = 0m;
            foreach (var s in selections)
            {
                var group = groups.First(g => g.GroupId == s.GroupId);
                switch (s.Type)
                {
                    case ModifierType.Single:
                    case ModifierType.Multi:
                        if (s.OptionIds is null) break;
                        foreach (var id in s.OptionIds)
                            sum += group.Options.First(o => o.OptionId == id).PriceImpact;
                        break;

                    case ModifierType.Textbox:
                        if (s.TextEntries is null) break;
                        foreach (var te in s.TextEntries)
                            if (!string.IsNullOrWhiteSpace(te.Value))
                                sum += group.Options.First(o => o.OptionId == te.OptionId).PriceImpact;
                        break;
                }
            }
            return basePrice + sum;
        }
    }

}
