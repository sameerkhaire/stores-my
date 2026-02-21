using Common.Utility.Models;
using StoreInterface.Models.Item;
using StoresUI.Shared.Utils;
using System.Globalization;
using Common.Utility.Extensions;

namespace StoreUI.Pages.Services
{
    /// <summary>
    /// Synchronizes button layouts with the latest item details.
    /// Ensures buttons display accurate name, category, image, and price data.
    /// </summary>
    public sealed class ButtonLayoutSyncService
    {
        private readonly IItemsRepository _itemsRepo;
        private readonly IButtonLayoutsRepository _layoutsRepo;

        public ButtonLayoutSyncService(IItemsRepository itemsRepo, IButtonLayoutsRepository layoutsRepo)
        {
            _itemsRepo = itemsRepo;
            _layoutsRepo = layoutsRepo;
        }

        /// <summary>
        /// Runs a full synchronization to update all button layouts across all items.
        /// Updates only fields related to item metadata (name, category, image, price).
        /// </summary>
        /// <param name="ct">Optional cancellation token.</param>
        public async Task RunAllItemsSyncAsync(CancellationToken ct = default)
        {
            var allItems = await _itemsRepo.GetAllItemsAsync(ct);
            var itemsById = allItems.ToDictionary(i => i.ItemId, StringComparer.OrdinalIgnoreCase);
            var summaries = await _layoutsRepo.SearchAllAsync(ct);

            foreach (var summary in summaries)
            {
                ct.ThrowIfCancellationRequested();

                var model = await _layoutsRepo.GetAsync(summary.ButtonLayoutId, ct);
                if (model is null) continue;

                var cfg = model.LayoutData ?? new ButtonLayoutConfigModel();
                var screens = cfg.ScreenConfigs ?? new List<ButtonLayoutScreenConfigModel>();
                var layoutUtc = Utilities.AsUtcOrMin(cfg.UpdateDate);
                var changed = false;

                foreach (var screen in screens)
                {
                    var buttons = screen.Buttons ?? new List<ButtonConfigModel>();
                    for (int i = 0; i < buttons.Count; i++)
                    {
                        var btn = buttons[i];
                        if (string.IsNullOrWhiteSpace(btn.ItemId))
                            continue;

                        if (!itemsById.TryGetValue(btn.ItemId!, out ItemInfoModel? item))
                            continue;

                        var itemUtc = Utilities.AsUtcOrMin(item.UpdateDate);

                     
                            btn.Item = item.Name;
                            btn.ItemCategoryId = item.CategoryId;
                            btn.ItemCategory = item.CategoryName;
                            btn.ImageId = item.ImageId;
                            btn.ItemPrice = item.PriceMax.HasValue && item.PriceMin != item.PriceMax
                                                            ? $"{item.PriceMin.ToString("C", CultureInfo.GetCultureInfo("en-US"))} - {item.PriceMax.Value.ToString("C", CultureInfo.GetCultureInfo("en-US"))}"
                                                            : item.PriceMin.ToString("C", CultureInfo.GetCultureInfo("en-US"));
                            changed = true;
                      
                    }
                }

                if (changed)
                {
                    var detail = model.ToButtonLayoutDetailModel();
                    detail.LayoutData = new ButtonLayoutConfigModel
                    {
                        UpdateDate = DateTime.UtcNow,
                        ScreenConfigs = screens
                    };
                    await _layoutsRepo.UpdateAsync(detail, ct);
                }
            }
        }

        /// <summary>
        /// Synchronizes a single item across all layouts where it's used.
        /// Only updates the fields that differ (name, category, image, price).
        /// </summary>
        /// <param name="itemId">The ID of the item to sync.</param>
        /// <param name="ct">Optional cancellation token.</param>
        public async Task SyncSingleItemAcrossLayoutsAsync(string itemId, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return;

            var item = await _itemsRepo.GetByIdAsync(itemId, ct);
            if (item is null)
                return;

            var summaries = await _layoutsRepo.SearchAllAsync(ct);

            foreach (var summary in summaries)
            {
                ct.ThrowIfCancellationRequested();

                var model = await _layoutsRepo.GetAsync(summary.ButtonLayoutId, ct);
                if (model is null) continue;

                var cfg = model.LayoutData ?? new ButtonLayoutConfigModel();
                var screens = cfg.ScreenConfigs ?? new List<ButtonLayoutScreenConfigModel>();

                var layoutUtc = Utilities.AsUtcOrMin(cfg.UpdateDate);
                var itemUtc = Utilities.AsUtcOrMin(item.UpdateDate);

                var changed = false;

                foreach (var screen in screens)
                {
                    var buttons = screen.Buttons ?? new List<ButtonConfigModel>();

                    for (int i = 0; i < buttons.Count; i++)
                    {
                        var btn = buttons[i];
                        if (string.IsNullOrWhiteSpace(btn.ItemId))
                            continue;

                        if (!string.Equals(btn.ItemId, itemId, StringComparison.OrdinalIgnoreCase))
                            continue;

                        var desiredPrice = string.Empty;

                        if (item.ItemAttributes?.Any() == true)
                        {
                            var prices = item.ItemAttributes
                                .Where(attr => attr.Price.HasValue)
                                .Select(attr => attr.Price.Value)
                                .ToList();

                            if (prices.Any())
                            {
                                var minPrice = prices.Min();
                                var maxPrice = prices.Max();

                                desiredPrice = minPrice == maxPrice
                                    ? minPrice.ToString("C", CultureInfo.GetCultureInfo("en-US"))
                                    : $"{minPrice.ToString("C", CultureInfo.GetCultureInfo("en-US"))} - {maxPrice.ToString("C", CultureInfo.GetCultureInfo("en-US"))}";
                            }
                            else
                            {
                                desiredPrice = item.Price.ToString("C", CultureInfo.GetCultureInfo("en-US"));
                            }
                        }
                        else
                        {
                            desiredPrice = item.Price.ToString("C", CultureInfo.GetCultureInfo("en-US"));
                        }

                        // Detect if anything actually differs
                        bool differs =
                            !string.Equals(btn.Item, item.Name, StringComparison.Ordinal) ||
                            !string.Equals(btn.ItemCategoryId, item.CategoryId, StringComparison.Ordinal) ||
                            !string.Equals(btn.ItemCategory, item.CategoryName, StringComparison.Ordinal) ||
                            !string.Equals(btn.ImageId, item.ImageIds?.FirstOrDefault(), StringComparison.Ordinal) ||
                            !string.Equals(btn.ItemPrice, desiredPrice, StringComparison.Ordinal);

                        // Update if the item is newer than the layout OR if we detect a field drift
                        if (itemUtc > layoutUtc || differs)
                        {
                            btn.Item = item.Name;
                            btn.ItemCategoryId = item.CategoryId;
                            btn.ItemCategory = item.CategoryName;
                            btn.ImageId = item.ImageIds?.FirstOrDefault();
                            btn.ItemPrice = desiredPrice;
                          

                            changed = true;
                        }
                    }
                }

                if (changed)
                {
                    var detail = model.ToButtonLayoutDetailModel();
                    detail.LayoutData = new ButtonLayoutConfigModel
                    {
                        UpdateDate = DateTime.UtcNow,
                        ScreenConfigs = screens
                    };

                    await _layoutsRepo.UpdateAsync(detail, ct);
                }
            }
        }
    }
}
