using StoreInterface.Code;

namespace Common.Utility.Models
{
    public class HeaderConfigurationModel 
    {
        public bool IsOnlineOfflineStatusVisible { get; set; }
        public bool IsSyncButtonVisible { get; set; }
        public bool IsSwitchLayoutButtonVisible { get; set; }
        public bool IsDateTimeVisible { get; set; }
        public bool IsSalePeriodVisible { get; set; }
        public bool IsPrinterSettingsVisible { get; set; }
        public bool IsPhysicalDrawerIconVisible { get; set; }
        public bool IsScannerIconVisible { get; set; }

        //    public bool IsTenantAndTerminalInfoVisible { get; set; }
    }

    public class DrawerEventInfoModel : LocalConfigBase
    {
        public bool IsEventExpireyConfirmed { get; set; }
        public string? EventId { get; set; } 
        public DateTime? EventExpiryShownDate { get; set; } 
    }
}
