
using StoreApi;
using StoreInterface.Models.Item;

namespace StoreUI.Pages.Services
{
    public sealed class TerminalItemsRepository : IItemsRepository
    {
        public async Task<IReadOnlyList<ItemInfoModel>> GetAllItemsAsync(CancellationToken ct = default)
        {
            var resp = await TerminalData.DataApi.ItemSearch(new ItemSearchRequest
            {
                IncludeInactive = false,
                Limit = int.MaxValue,
                ReturnCount = true,
                Order = 1,
                Offset = 0
            });

            return resp?.Data ?? new List<ItemInfoModel>();
        }

        public async Task<ItemModel?> GetByIdAsync(string itemId, CancellationToken ct = default)
        {
            var resp = await TerminalData.DataApi.ItemGet(new ItemIdRequest { ItemId = itemId });
            return resp?.Data;
        }
    }
}
