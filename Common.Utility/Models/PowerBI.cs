using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models
{
    public class PowerBI
    {
        public class PowerBIResponse
        {
            public string? embedToken { get; set; }
            public string? embedUrl { get; set; }
            public string? reportId { get; set; }
            public bool status { get; set; }
        }
    }
}
