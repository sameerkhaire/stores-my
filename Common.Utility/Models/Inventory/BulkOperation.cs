using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models.Inventory
{
    public class BulkOperationModel<T>
    {
        public T? Item { get; set; }
        public bool IsSuccess { get; set; }
        public bool IsDefault { get; set; }
        public string? ErrorMessage { get; set; }
    }
    public class BulkOperationResultHandler<T>
    {
        public List<BulkOperationModel<T>> Results { get; set; } = new List<BulkOperationModel<T>>();

        public IEnumerable<T> GetSuccessfulItems()
        {
            return Results.Where(r => r.IsSuccess).Select(r => r.Item);
        }
        public IEnumerable<T> GetDefaultItems()
        {
            return Results.Where(r => r.IsDefault).Select(r => r.Item);
        }

        public IEnumerable<T> GetFailedItems()
        {
            return Results.Where(r => !r.IsSuccess).Select(r => r.Item);
        }
    }
}
