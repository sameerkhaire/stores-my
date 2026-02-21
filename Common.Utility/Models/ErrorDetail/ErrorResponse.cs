using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.ErrorDetail
{
    public class ErrorResponse
    {
        public string Message { get; set; }
        public List<ErrorDetail> Errors { get; set; }
    }
}
