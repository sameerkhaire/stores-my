using StoreInterface.Models.Color;
using StoreInterface.Models.Location;

namespace Common.Utility.Models
{
    public class ButtonLayoutDetailModel : IEquatable<ButtonLayoutDetailModel>
    {
        public string ButtonLayoutId { get; set; } = string.Empty;
        
        public string Name { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
        
        public bool Active { get; set; } = true;
        
        public string TenantId { get; set; } = string.Empty;

        public string TenantName { get; set; } = string.Empty;
        
        public ButtonLayoutConfigModel? LayoutData { get; set; }

        public bool Equals(ButtonLayoutDetailModel? other)
        {
            if (other is null) return false;
            return ButtonLayoutId == other.ButtonLayoutId &&
                   Name == other.Name &&
                   Description == other.Description &&
                   TenantId == other.TenantId &&
                   TenantName == other.TenantName &&
                   Active == other.Active &&
                   (LayoutData?.Equals(other.LayoutData) ?? other.LayoutData is null);
        }

        public override int GetHashCode() =>
            HashCode.Combine(ButtonLayoutId, Name, Description, TenantId, TenantName, Active, LayoutData);
    }

    public class ButtonLayoutConfigModel : IEquatable<ButtonLayoutConfigModel>
    {
        public List<string> ScreenNames
        {
            get { return ScreenConfigs.Select((screenConfig) => screenConfig.Id).ToList(); }
        }

        public List<ButtonLayoutScreenConfigModel> ScreenConfigs { get; set; } = new();

        public DateTime UpdateDate { get; set; }

        public bool Equals(ButtonLayoutConfigModel? other)
        {
            if (other is null) return false;
            return ScreenConfigs.SequenceEqual(other.ScreenConfigs) &&
                   UpdateDate.Equals(other.UpdateDate);
        }
    }

    public class ButtonLayoutScreenConfigModel : IEquatable<ButtonLayoutScreenConfigModel>
    {
        public string Id { get; set; } = string.Empty;
        public int Rows { get; set; }
        public int Columns { get; set; }
        public List<ButtonConfigModel> Buttons { get; set; } = new();

        public List<ButtonConfigModel> OriginalButtons { get; set; } = new();

        public bool Equals(ButtonLayoutScreenConfigModel? other)
        {
            if (other is null) return false;
            return Id == other.Id &&
                   Rows == other.Rows &&
                   Columns == other.Columns &&
                   Buttons.SequenceEqual(other.Buttons) &&
                   OriginalButtons.SequenceEqual(other.OriginalButtons);
        }
    }

    public class ButtonConfigModel : IEquatable<ButtonConfigModel>
    {
        public int? Type { get; set; }
        public string? Id { get; set; }
        public string? Item { get; set; }
        public string? ItemId { get; set; }
        public string? ImageId { get; set; }
        public string? ItemPrice { get; set; }
        public int RowPosition { get; set; }
        public string? ItemCategory { get; set; }
        public string? ItemCategoryId { get; set; }
        public List<LocationModel>? Locations { get; set; } = new();
        public ColorModel TextColor { get; set; } = new()
        {
            Name = "Black",
            Value = "#000000"
        };
        
        public int ColumnPosition { get; set; }
        public bool ShowImageOnButton { get; set; }
        public ColorModel ButtonColor { get; set; } = new()
        {
            Name = "Cool Teal",
            Value = "#A4CCC8"
        };
        
        public string? NavigationName { get; set; }
        public string? NavigationTarget { get; set; }
        public bool ShowPriceOnButton { get; set; } = true;
        public bool ShowAddButtonTextOnButton { get; set; }
        public bool ShowAdditionalInfoOnButton { get; set; }
        public bool ShowItemNameOnButton { get; set; } = true;
        public bool IsItemLoaded { get; set; } = false;
        public bool IsOutOfStock { get; set; } = false;

        public bool Equals(ButtonConfigModel? other)
        {
            if (other is null) return false;
            return
                Type == other.Type &&
                Id == other.Id &&
                Item == other.Item &&
                ItemId == other.ItemId &&
                ImageId == other.ImageId &&
                RowPosition == other.RowPosition &&
                ItemCategory == other.ItemCategory &&
                ItemCategoryId == other.ItemCategoryId &&
                ColumnPosition == other.ColumnPosition &&
                ShowImageOnButton == other.ShowImageOnButton &&
                NavigationName == other.NavigationName &&
                NavigationTarget == other.NavigationTarget &&
                ShowPriceOnButton == other.ShowPriceOnButton &&
                ShowAddButtonTextOnButton == other.ShowAddButtonTextOnButton &&
                ShowAdditionalInfoOnButton == other.ShowAdditionalInfoOnButton &&
                ShowItemNameOnButton == other.ShowItemNameOnButton &&
                TextColor.SortOrder == other.TextColor.SortOrder &&
                (Locations ?? []).SequenceEqual(other.Locations ?? []) &&
                ButtonColor.SortOrder == other.ButtonColor.SortOrder;
        }
    }

    public class LayoutCopyOption<T>
    {
        public string Name { get; set; } = string.Empty;

        public string LayoutId { get; set; } = string.Empty;

        public T? LayoutConfig { get; set; }
    }
}