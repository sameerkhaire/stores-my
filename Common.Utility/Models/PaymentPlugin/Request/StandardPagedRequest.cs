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
    /// Used as a base for paged requests.
    /// </summary>
    public class StandardPagedRequest : StandardRequest
    {
        /// <summary>
        /// Offset.  Defaults to 0
        /// </summary>
        [JsonIgnore]
        [ToQuery(Name = "offset")]
        public int Offset { get; set; } = 0;

        /// <summary>
        /// Number of records to return.  Defaults to 20
        /// </summary>
        [JsonIgnore]
        [ToQuery(Name = "limit")]
        public int Limit { get; set; } = 20;

        /// <summary>
        /// Order.   1= ascending,  -1 = descending.  0 = default (default system sorting preference)
        /// </summary>
        [JsonIgnore]
        [ToQuery(Name = "order")]
        public int Order { get; set; } = 0;

        /// <summary>
        /// Comma delimited list of fields to sort by.
        /// </summary>
        [JsonIgnore]
        [ToQuery(Name = "sortBy")]
        public string? SortBy { get; set; }


        /// <summary>
        /// Should the total number of records be returned?
        /// </summary>
        [JsonIgnore]
        [ToQuery(Name = "returnCount")]
        public bool ReturnCount { get; set; }
    }
}
