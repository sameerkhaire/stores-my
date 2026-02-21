using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.Settings.ManageQuantityAndPrice
{
    public class BulkAdjustData
    {
        public int? Quantity { get; set; }
        public decimal? Price { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
