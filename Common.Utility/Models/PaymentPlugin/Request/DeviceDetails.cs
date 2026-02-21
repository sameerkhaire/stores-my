using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PaymentPlugin.Request
{
    public class DeviceDetails
    {
        public string Device { get; set; }
        public string Browser { get; set; }
        public string OS { get; set; }
        public string AppVersion { get; set; }
        public string BuildVersion { get; set; }
    }
}
