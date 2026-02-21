using Common.Utility.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PaymentPlugin.Request
{
    /// <summary>
    /// 
    /// </summary>
    public class StandardRequest
    {
        /// <summary>
        /// Language version.  typically specified in the query string.  ie.    ?lang=us
        /// </summary>
        [ToQuery(Name = "lang")]
        [JsonIgnore]
        public string? Lang { get; set; } = string.Empty;

        /// <summary>
        /// The requestId, used for logging and will be forwarded when the API calls other APIs (where possible)
        /// </summary>
        [ToHeader(Name = "requestId")]
        [JsonIgnore]
        public string RequestId { get; set; } = "";
    }
}
