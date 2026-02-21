using Common.Utility.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PaymentPlugin.Request
{
    public class PluginCartItem
    {
        /// <summary>
        /// The Bearer Token used for authorization for API calls. It Should be liken Bearer "Token
        /// </summary>
        [ToHeader(Name = "Authorization")]
        [JsonIgnore]
        public string Token { get; set; } = "";

        public string applicationItemId { get; set; } = string.Empty;

        public string applicationKey { get; set; } = string.Empty;

        public string commodityCode { get; set; } = string.Empty;

        public string description { get; set; } = string.Empty;

        public decimal discountAmount { get; set; } = 0;

        public string expirationDate { get; set; } = string.Empty;

        public string groupName { get; set; } = string.Empty;

        public decimal itemConvenienceFee { get; set; } = 0;

        public decimal itemTransactionFee { get; set; } = 0;

        public int maxQuantityAllowed { get; set; } = 0;

        public string merchantAccountKey { get; set; } = string.Empty;

        public decimal originalUnitPrice { get; set; } = 0;

        public string productCode { get; set; } = string.Empty;

        public string productKey { get; set; } = string.Empty;

        public int quantity { get; set; } = 0;

        public string tags { get; set; } = string.Empty;

        public bool taxable { get; set; } = false;

        public string unitOfMeasure { get; set; } = string.Empty;

        public decimal unitPrice { get; set; } = 0;
    }
}
