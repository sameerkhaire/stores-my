using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models
{
    public class BarcodeResult
    {
        public bool IsSuccess { get; set; }
        public string? Data { get; set; }
        public string? Message { get; set; }
    }
}
