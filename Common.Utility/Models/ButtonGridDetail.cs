using StoreInterface.Models.Color;

namespace Common.Utility.Models
{
    public class ButtonGridDetail
    {
        public object Id { get; set; }
        public int? ButtonType { get; set; }
        public string? ItemCategory { get; set; }
        public string? Item { get; set; }
        public string? Identifier { get; set; }
        public ColorModel ButtonColor { get; set; }
        public ColorModel TextColor { get; set; }
        public string? NavigationTarget { get; set; }
        public string? NavigationName { get; set; }
        public string? ActionName { get; set; }
        public int RowPosition { get; set; }
        public int ColumnPosition { get; set; }
        public bool ShowImageOnButton { get; set; }
        public bool ShowPriceOnButton { get; set; } = true;
        public bool ShowAdditionalInfoOnButton { get; set; }
        public bool ShowItemNameOnButton { get; set; } = true;
        public bool ShowAddButtonTextOnButton { get; set; }
        public string ButtonImage { get; set; } = "";
    }
}
