using Common.Utility.Attributes;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.PaymentPlugin.Response
{
    public class StandardPagedResponse<T> : StandardResponse<T>
    {
        // Property of type T
        public T Value { get; set; }


        // Constructor that initializes the property with itself (optional)
        public StandardPagedResponse(T value) : base(value)
        {
            Value = value;
        }
        // Method that returns an instance of PagableVM<T> with the same T type
        public StandardPagedResponse<T> Self => this;

        [JsonIgnore]
        [ToHeader(Name = "X-total-count")]
        public int PagedTotalCount { get; set; }
    }
}
