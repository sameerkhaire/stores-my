using StoreInterface.Models.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models
{
    public class ButtonConfigDefaultValue
    {
        public int ButtonType { get; set; }
        public string ButtonTypeName { get; set; }
        public List<ItemCategory> ItemCategories { get; set; }
        public List<ItemInfoModel> CatetoryItems { get; set; }
        public List<ButtonLayoutScreenConfigModel> NavigationTarget { get; set; }
        public string NavigationName { get; set; }
        public string ActionName { get; set; }
    }
}
