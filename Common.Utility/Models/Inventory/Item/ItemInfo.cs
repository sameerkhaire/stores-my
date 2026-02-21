using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NPOI.Util;
using StoreInterface.Models.Item;

namespace Common.Utility.Models.Inventory.Item
{
    public class ItemInfo
    {
        public string ItemId { get; set; } = "";
        public string Name { get; set; } = "";
        public string Description { get; set; } = "";
        public string UnitId { get; set; } = "";
        public string UnitName { get; set; } = "";
        public string UnitAbbreviation { get; set; } = "";
        public string CategoryId { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string BrandId { get; set; } = "";
        public bool Taxable { get; set; } = false;
        public string BrandName { get; set; } = "";
        public string AdditionalInfo { get; set; } = "";
        public bool Active { get; set; } = true;
        public decimal Price { get; set; } = default(decimal);
        public bool VariablePrice { get; set; } = false;
        public bool AllowNote { get; set; } = false;
        public bool TrackInventory { get; set; } = false;
        public int? Quantity { get; set; }
        public int? ReorderPoint { get; set; }
        public List<string>? ImageIds { get; set; }
        public string MerchantKey { get; set; } = "";
        public string MerchantName { get; set; } = "";
        public string Sku { get; set; } = "";
        public string Barcode { get; set; } = "";
        public Dictionary<string, List<string>>? Attributes { get; set; }
        public List<ItemAttributeModel>? ItemAttributes { get; set; }
        public List<ModifierGroupModel>? ModifierGroups { get; set; } = null;
        public DateTime UpdateDate { get; set; } = DateTime.UtcNow;
        public bool IsEditModeActive { get; set; } = false;
        public bool IsErrorForProperReason { get; set; } = false;
        public string ErrorMsgForProperReason { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    public static class ItemInfoExtension
    {
        public static List<ItemInfo> CovertToItemInfoList (this List<ItemModel> infoModelList)
        {
            var itemInfoList = new List<ItemInfo>();
            foreach (var item in infoModelList)
            {
                ItemInfo itemInfo = new ItemInfo()
                {
                    ItemId = item.ItemId,
                    Name = item.Name,
                    Sku = item.Sku,
                    Description = item.Description,
                    UnitId = item.UnitId,
                    UnitName = item.UnitName,
                    UnitAbbreviation = item.UnitAbbreviation,
                    CategoryId = item.CategoryId,
                    CategoryName = item.CategoryName,
                    BrandId = item.BrandId,
                    BrandName = item.BrandName,
                    AdditionalInfo = item.AdditionalInfo,
                    Active = item.Active,
                    Price = item.Price,
                    TrackInventory = item.TrackInventory,
                    Taxable = item.Taxable,
                    ImageIds = item.ImageIds,
                    VariablePrice = item.VariablePrice,
                    Quantity = item.Quantity,
                    Barcode = item.Barcode,
                    MerchantKey = item.MerchantKey,
                    MerchantName = item.MerchantName,
                    ReorderPoint = item.ReorderPoint,
                    UpdateDate = item.UpdateDate,
                    AllowNote = item.AllowNote,
                    Attributes = item.Attributes,
                    ItemAttributes = item.ItemAttributes,
                    ModifierGroups = item.ModifierGroups,
                };
                itemInfoList.Add(itemInfo);
            }
            return itemInfoList;
        }

        public static ItemModel ConvertItemInfoToItemModel(this ItemInfo? itemInfo)
        {
            return itemInfo == null ? new ItemModel() : new ItemModel() 
            {
                ItemId = itemInfo.ItemId,
                Name = itemInfo.Name,
                Sku = itemInfo.Sku,
                Description = itemInfo.Description,
                UnitId = itemInfo.UnitId,
                UnitName = itemInfo.UnitName,
                UnitAbbreviation = itemInfo.UnitAbbreviation,
                CategoryId = itemInfo.CategoryId,
                CategoryName = itemInfo.CategoryName,
                BrandId = itemInfo.BrandId,
                BrandName = itemInfo.BrandName,
                AdditionalInfo = itemInfo.AdditionalInfo,
                Active = itemInfo.Active,
                Price = itemInfo.Price,
                TrackInventory = itemInfo.TrackInventory,
                Taxable = itemInfo.Taxable,
                ImageIds = itemInfo.ImageIds,
                VariablePrice = itemInfo.VariablePrice,
                Quantity = itemInfo.Quantity,
                Barcode = itemInfo.Barcode,
                MerchantKey = itemInfo.MerchantKey,
                MerchantName = itemInfo.MerchantName,
                ReorderPoint = itemInfo.ReorderPoint,
                UpdateDate = itemInfo.UpdateDate,
                AllowNote = itemInfo.AllowNote,
                Attributes = itemInfo.Attributes,
                ItemAttributes = itemInfo.ItemAttributes,
                ModifierGroups = itemInfo.ModifierGroups,
            };
        }

        public static ItemCreateUpdateRequest ConvertItemInfoToItemRequestModel(this ItemInfo? itemInfo)
        {
            return itemInfo == null ? new ItemCreateUpdateRequest() : new ItemCreateUpdateRequest() 
            {
                ItemId = itemInfo.ItemId,
                Name = itemInfo.Name,
                Description = itemInfo.Description,
                Taxable = itemInfo.Taxable,
                UnitId = itemInfo.UnitId,
                CategoryId = itemInfo.CategoryId,
                BrandId = itemInfo.BrandId,
                AdditionalInfo = itemInfo.AdditionalInfo,
                Active = itemInfo.Active,
                Price = itemInfo.Price,
                TrackInventory = itemInfo.TrackInventory,
                VariablePrice = itemInfo.VariablePrice,
                AllowNote = itemInfo.AllowNote,
                ReorderPoint = itemInfo.ReorderPoint,
                ImageIds = itemInfo.ImageIds,
                MerchantKey = itemInfo.MerchantKey,
                Sku = itemInfo.Sku,
                Barcode = itemInfo.Barcode,
                Attributes = itemInfo.Attributes,
                ItemAttributes = GetItemAttributesWithoutQuantity(itemInfo.ItemAttributes),
                ModifierGroups = itemInfo.ModifierGroups,
            };
        }
        
        public static ItemCreateUpdateRequest ConvertItemModelToItemRequestModel(this ItemModel? itemModel)
        {
            return itemModel == null ? new ItemCreateUpdateRequest() : new ItemCreateUpdateRequest() 
            {
                ItemId = itemModel.ItemId,
                Name = itemModel.Name,
                Description = itemModel.Description,
                Taxable = itemModel.Taxable,
                UnitId = itemModel.UnitId,
                CategoryId = itemModel.CategoryId,
                BrandId = itemModel.BrandId,
                AdditionalInfo = itemModel.AdditionalInfo,
                Active = itemModel.Active,
                Price = itemModel.Price,
                TrackInventory = itemModel.TrackInventory,
                VariablePrice = itemModel.VariablePrice,
                AllowNote = itemModel.AllowNote,
                ReorderPoint = itemModel.ReorderPoint,
                ImageIds = itemModel.ImageIds,
                MerchantKey = itemModel.MerchantKey,
                Sku = itemModel.Sku,
                Barcode = itemModel.Barcode,
                Attributes = itemModel.Attributes,
                ItemAttributes = GetItemAttributesWithoutQuantity(itemModel.ItemAttributes),
                ModifierGroups = itemModel.ModifierGroups,
            };
        }

        private static List<ItemAttributeModel>? GetItemAttributesWithoutQuantity(List<ItemAttributeModel>? attributeModels)
        {
            if (attributeModels == null || attributeModels.Count == 0)
            {
                return attributeModels;
            }

            List<ItemAttributeModel> list = [];
            attributeModels.ForEach(attribute => 
            {
                var data = new ItemAttributeModel()
                {
                    Attributes = attribute.Attributes,
                    ItemId = attribute.ItemId,
                    Sku = attribute.Sku,
                    Barcode = attribute.Barcode,
                    Price = attribute.Price,
                    ReorderPoint = attribute.ReorderPoint,
                    ImageIds = attribute.ImageIds,
                    Active = attribute.Active,
                };
                list.Add(data);
            });
            return list;
        }
    }
}
