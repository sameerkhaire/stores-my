using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Network
{
    public interface IHttpClientHelper
    {
        Task<(O? Result, string? ErrorMessage)> GetItem<O>(string apiUrl);
        Task<(O? Result, string? ErrorMessage)> GetItem<I, O>(I data, string apiUrl);
        Task<(O? Result, string? ErrorMessage)> PostItem<O>(string apiUrl);
        Task<(O? Result, string? ErrorMessage)> PostItem<I, O>(I data, string apiUrl);
        Task<(O? Result, string? ErrorMessage)> PutItem<I, O>(I data, string apiUrl);
        Task<(O? Result, string? ErrorMessage)> DeleteItem<O>(string apiUrl);
        Task<(O? Result, string? ErrorMessage)> PatchItem<I, O>(I data, string apiUrl);
    }
}
