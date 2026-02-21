using StoreInterface.Models.Color;
using StoreInterface.Models.Screen;

namespace Common.Utility.Models.ScreenLayoutModels
{
    public class DashboardLayoutDetail(ScreenLayoutModel<ScreenLayoutListModel> inner)
        : IEquatable<DashboardLayoutDetail>
    {
        private readonly ScreenLayoutModel<ScreenLayoutListModel> _inner =
            inner ?? throw new ArgumentNullException(nameof(inner));
        
        public ScreenLayoutModel<ScreenLayoutListModel>? Inner => _inner;

        public string ScreenLayoutId
        {
            get => _inner.ScreenLayoutId;
            set => _inner.ScreenLayoutId = value;
        }

        public string Name
        {
            get => _inner.Name;
            set => _inner.Name = value.Trim();
        }

        public string Description
        {
            get => _inner.Description;
            set => _inner.Description = value.Trim();
        }

        public string TenantId
        {
            get => _inner.TenantId;
            set => _inner.TenantId = value;
        }

        public string TenantName
        {
            get => _inner.TenantName;
            set => _inner.TenantName = value;
        }

        public bool Active
        {
            get => _inner.Active;
            set => _inner.Active = value;
        }

        public ScreenLayoutListModel? LayoutData
        {
            get => _inner.LayoutData;
            set => _inner.LayoutData = value;
        }

        public bool Equals(DashboardLayoutDetail? other)
        {
            if (ReferenceEquals(this, other)) return true;
            if (other is null) return false;
            return ScreenLayoutId == other.ScreenLayoutId &&
                   Name == other.Name &&
                   Description == other.Description &&
                   TenantId == other.TenantId &&
                   TenantName == other.TenantName &&
                   Active == other.Active &&
                   (LayoutData?.Equals(other.LayoutData) ?? other.LayoutData is null);
        }

        public override int GetHashCode() =>
            HashCode.Combine(ScreenLayoutId, Name, Description, TenantId, TenantName, Active, LayoutData);

        // Outbound implicit conversion (lets this be passed where base model is expected)
        public static implicit operator ScreenLayoutModel<ScreenLayoutListModel>?(DashboardLayoutDetail? d) =>
            d?._inner;

        // Inbound explicit conversion (clearer than implicit both ways)
        public static explicit operator DashboardLayoutDetail(ScreenLayoutModel<ScreenLayoutListModel> inner) =>
            new(inner);
    }

    public class ScreenLayoutListModel : IEquatable<ScreenLayoutListModel>
    {
        public int Index { get; set; }
        public List<DeviceTypeScreenLayoutConfiguration> DeviceTypeScreenConfigList { get; set; } = new();

        public bool Equals(ScreenLayoutListModel? other)
        {
            if (other is null) return false;
            var isEqual = Index == other.Index &&
                          DeviceTypeScreenConfigList.SequenceEqual(other.DeviceTypeScreenConfigList);
            return isEqual;
        }
    }

    public class DeviceTypeScreenLayoutConfiguration : IEquatable<DeviceTypeScreenLayoutConfiguration>
    {
        public int DeviceType { get; set; } = 0;
        public int TotalViewPortHeight { get; set; } = 0;
        public int TotalViewPortWidth { get; set; } = 0;
        public int Rows { get; set; }
        public int Columns { get; set; }
        public List<ScreenLayoutDetailsModel> DeviceTabScreenLayoutList { get; set; } = new();
        public List<DragModel> DragModels { get; set; } = new();

        public bool Equals(DeviceTypeScreenLayoutConfiguration? other)
        {
            if (other is null) return false;
            var isEqual = Rows == other.Rows &&
                          Columns == other.Columns &&
                          DeviceType == other.DeviceType &&
                          DragModels.SequenceEqual(other.DragModels) &&
                          TotalViewPortWidth == other.TotalViewPortWidth &&
                          TotalViewPortHeight == other.TotalViewPortHeight &&
                          DeviceTabScreenLayoutList.SequenceEqual(other.DeviceTabScreenLayoutList);
            return isEqual;
        }
    }

    public class ScreenLayoutDetailsModel : IEquatable<ScreenLayoutDetailsModel>
    {
        public int ScreenDetailId { get; set; }
        public int ScreenId { get; set; }
        public int WidgetId { get; set; }
        public string WidgetName { get; set; }
        public string WidgetImage { get; set; }
        public Cart? CartObj { get; set; }
        public ItemList? ItemListObj { get; set; }
        public PageNavigation? PageNavigationObj { get; set; }
        public Header? HeaderObj { get; set; }
        public string? TextObj { get; set; }
        public string? UploadedMediaId { get; set; }
        public bool IsItemSelected { get; set; }
        public string Identifier { get; set; }
        public bool IsMerged { get; set; }

        public double? Height { get; set; }

        public double? Width { get; set; }

        public LayoutSwitchModel? LayoutSwitchModel { get; set; }

        public bool Equals(ScreenLayoutDetailsModel? other)
        {
            if (other is null) return false;
            var isEqual = ScreenId == other.ScreenId &&
                          WidgetId == other.WidgetId &&
                          IsMerged == other.IsMerged &&
                          WidgetName == other.WidgetName &&
                          Identifier == other.Identifier &&
                          WidgetImage == other.WidgetImage &&
                          ScreenDetailId == other.ScreenDetailId &&
                          IsItemSelected == other.IsItemSelected &&
                          UploadedMediaId == other.UploadedMediaId &&
                          LayoutSwitchModel == (other.LayoutSwitchModel) == true &&
                          Width == null && other.Width == null || Width?.Equals(other.Width) == true &&
                          Height == null && other.Height == null || Height?.Equals(other.Height) == true &&
                          CartObj == null && other.CartObj == null || CartObj?.Equals(other.CartObj) == true &&
                          TextObj == null && other.TextObj == null || TextObj?.Equals(other.TextObj) == true &&
                          HeaderObj == null && other.HeaderObj == null || HeaderObj?.Equals(other.HeaderObj) == true &&
                          ItemListObj == null && other.ItemListObj == null ||
                          ItemListObj?.Equals(other.ItemListObj) == true &&
                          PageNavigationObj == null && other.PageNavigationObj == null ||
                          PageNavigationObj?.Equals(other.PageNavigationObj) == true;
            return isEqual;
        }
    }

    public class Cart : IEquatable<Cart>
    {
        public string? FontSize { get; set; }
        public bool RemoveItemWithTap { get; set; } = true;
        public bool CollapsePaymentDetails { get; set; }

        public string SmallFontSize
        {
            get
            {
                var fontSize = 18;
                if (FontSize != null)
                {
                    int.TryParse(FontSize.Substring(0, 2), out fontSize);
                }

                return string.Format("{0}px", fontSize - 3);
            }
        }

        public bool Equals(Cart? other)
        {
            if (other is null) return false;
            var isEqual = FontSize?.Equals(other.FontSize) == true &&
                          RemoveItemWithTap == other.RemoveItemWithTap &&
                          CollapsePaymentDetails == other.CollapsePaymentDetails;
            return isEqual;
        }
    }

    public class ItemList : IEquatable<ItemList>
    {
        public string ButtonLayoutId { get; set; } = string.Empty;
        public string ButtonLayoutName { get; set; } = string.Empty;
        public int ViewButtonLayoutAs { get; set; }
        public string CustomButtonSize { get; set; } = string.Empty;
        public string CustomTextSize { get; set; } = string.Empty;
        public bool ShowSearchBar { get; set; } = false;
        public bool ShowButtonLayoutName { get; set; } = false;

        public bool ShowQuickFilters { get; set; } = false;

        public bool Equals(ItemList? other)
        {
            if (other is null) return false;
            var isEqual = ShowSearchBar == other.ShowSearchBar &&
                          ButtonLayoutId == other.ButtonLayoutId &&
                          CustomTextSize == other.CustomTextSize &&
                          CustomButtonSize == other.CustomButtonSize &&
                          ViewButtonLayoutAs == other.ViewButtonLayoutAs &&
                          ShowButtonLayoutName == other.ShowButtonLayoutName &&
                          ShowQuickFilters == other.ShowQuickFilters;
            return isEqual;
        }
    }

    public class PageNavigation : IEquatable<PageNavigation>
    {
        public string UUID = string.Empty;
        public string PageName { get; set; } = string.Empty;
        public string NavigationPath { get; set; } = string.Empty;

        public bool Equals(PageNavigation? other)
        {
            if (other is null) return false;
            var isEqual = PageName == other.PageName &&
                          NavigationPath == other.NavigationPath;
            return isEqual;
        }
    }


    public class Header : IEquatable<Header>
    {
        public bool ServerStatus { get; set; }
        public bool OnlineOfflineModeStatus { get; set; }
        public bool SyncButton { get; set; }
        public bool Clock { get; set; }
        public bool TenantAndTerminalInfo { get; set; }
        public bool SalePeriod { get; set; }
        public bool LocationSite { get; set; }

        public bool Equals(Header? other)
        {
            if (other is null) return false;
            var isEqual = Clock == other.Clock &&
                          SalePeriod == other.SalePeriod &&
                          SyncButton == other.SyncButton &&
                          LocationSite == other.LocationSite &&
                          ServerStatus == other.ServerStatus &&
                          TenantAndTerminalInfo == other.TenantAndTerminalInfo &&
                          OnlineOfflineModeStatus == other.OnlineOfflineModeStatus;
            return isEqual;
        }
    }

    public class FileUpload : IEquatable<FileUpload>
    {
        public string Id { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string FileSize { get; set; } = string.Empty;
        public string FileMIMEType { get; set; } = string.Empty;
        public string FileBase64 { get; set; } = string.Empty;
        public double Progress { get; set; } = 0;
        public byte[] fileBytes { get; set; } = Array.Empty<byte>();
        public string FileUrl { get; set; } = string.Empty;

        public bool Equals(FileUpload? other)
        {
            if (other is null) return false;
            var isEqual = Id == other.Id &&
                          FileName == other.FileName &&
                          FileSize == other.FileSize &&
                          FileBase64 == other.FileBase64 &&
                          FileMIMEType == other.FileMIMEType;
            return isEqual;
        }
    }


    public class LayoutSwitchModel : IEquatable<LayoutSwitchModel>
    {
        public ColorModel? _backgroundModel { get; set; }

        public ColorModel? BackgroundSelectedColor
        {
            get { return _backgroundModel; }
            set { _backgroundModel = value; }
        }

        public ColorModel? FontSelectedColor { get; set; }

        public string? FontSize { get; set; }

        public bool Equals(LayoutSwitchModel? other)
        {
            if (other is null) return false;
            var isEqual =
                BackgroundSelectedColor?.Equals(other.BackgroundSelectedColor) == true &&
                FontSelectedColor?.Equals(other.FontSelectedColor) == true;
            return isEqual;
        }
    }
}