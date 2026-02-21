using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PaymentPlugin.Request
{
    public class ApplicationCustomData
    {
        public int IntUserId { get; set; }
        public string TransactionType { get; set; }
        public bool ApplyMealBalanceSw { get; set; }
        public DeviceDetails DeviceDetails { get; set; }
        public bool IsGuestUser { get; set; }
        public int IntLanguageId { get; set; }
        public string GuestUserEmail { get; set; }
    }
}
