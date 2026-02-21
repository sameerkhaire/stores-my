using Common.Utility.Models.ScreenLayoutModels;

namespace Common.Utility.Models
{
    /// <summary>
    /// This class will be coming filled with the data of all screen configurations.
    /// 
    /// This class has been made separate because keeping this inside ScreenLayoutListModel would
    /// bulk out the instance and would become hard to load with API. Hence separating the is instance 
    /// based on separate API structure's response.
    /// </summary>
    public class CopyFromScreenLayout
    {
        /// <summary>
        /// This param will contain all the list of layout from which user can copy and apply same layout
        /// structure to the existing screen layout.
        /// </summary>
        public List<DeviceTypeScreenLayoutConfiguration> DeviceTypeConfigList { get; set; } = new();
    }
}
