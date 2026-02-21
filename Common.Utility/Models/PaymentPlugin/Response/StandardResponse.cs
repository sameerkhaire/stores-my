using Common.Utility.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Common.Utility.Models.PaymentPlugin.Response
{
    public class StandardResponse<T>
    {
        // Property of type T
        public T Value { get; set; }


        // Constructor that initializes the property with itself (optional)
        public StandardResponse(T value)
        {
            Value = value;
        }
        // Method that returns an instance of PagableVM<T> with the same T type
        public StandardResponse<T> Self => this;

        [JsonIgnore]
        [ToHeader(Name = "requestId")]
        public string RequestId { get; set; }
    }
}
