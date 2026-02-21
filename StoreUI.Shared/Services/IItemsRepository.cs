using StoreInterface.Models.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StoreUI.Pages.Services
{
    public interface IItemsRepository
    {
        Task<IReadOnlyList<ItemInfoModel>> GetAllItemsAsync(CancellationToken ct = default);
        Task<ItemModel?> GetByIdAsync(string itemId, CancellationToken ct = default);
    }
}
