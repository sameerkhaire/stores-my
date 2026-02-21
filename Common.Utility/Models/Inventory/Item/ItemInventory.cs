using System.Runtime.Serialization;
using Common.Utility.Models.ScreenLayoutModels;
using StoreInterface.Models.Item;

namespace Common.Utility.Models.Inventory.Item
{
    public class ItemInventory : IEquatable<ItemInventory>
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
        public string TaxClassId { get; set; } = "";
        public decimal Price { get; set; } = default(decimal);
        public bool TrackInventory { get; set; } = false;
        public bool VariablePrice { get; set; } = false;
        public int? Quantity { get; set; }
        public int? ReorderPoint { get; set; }
        public List<string>? ImageIds { get; set; }
        public string MerchantKey { get; set; } = "";
        public string MerchantName { get; set; } = "";
        public string Sku { get; set; } = "";
        public string Barcode { get; set; } = "";
        public bool AllowNote { get; set; } = false;
        public Dictionary<string, List<string>>? Attributes { get; set; }
        public List<ItemAttributeModel>? ItemAttributes { get; set; }
        public List<ModifierGroupModel>? ModifierGroups { get; set; } = null;
        public DateTime UpdateDate { get; set; } = DateTime.UtcNow;
        public bool AreAnyItemAttributesAndValues { get; set; } = false;
        public bool ManageLocations { get; set; } = false;
        public List<ItemLocation>? Locations { get; set; }
        public string? BarcodeImageBase64 { get; set; }
        public List<FileUpload>? UploadedItemGroupImages { get; set; }
        public List<AttributesAndValue>? AttributesAndValues { get; set; }
        public List<VariantsList>? VariantsList { get; set; }
        public List<ModifiersGroupValidationFlag>? ModifierGroupsValidation { get; set; }
        public bool Equals(ItemInventory? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.AreAnyItemAttributesAndValues == this.AreAnyItemAttributesAndValues &&
                   other.ManageLocations == this.ManageLocations &&
                   other.Name == this.Name &&
                   other.Description == this.Description &&
                   other.AdditionalInfo == this.AdditionalInfo &&
                   other.CategoryId == this.CategoryId &&
                   other.TaxClassId == this.TaxClassId &&
                   other.MerchantKey == this.MerchantKey &&
                   other.UnitId == this.UnitId &&
                   other.BrandId == this.BrandId &&
                   other.Price == this.Price &&
                   other.VariablePrice == this.VariablePrice &&
                   other.TrackInventory == this.TrackInventory &&
                   other.Quantity == this.Quantity &&
                   other.ReorderPoint == this.ReorderPoint &&
                   other.Sku == this.Sku &&
                   other.Barcode == this.Barcode &&
                   other.ModifierGroups?.SequenceEqual(this.ModifierGroups ?? []) == true &&
                   (this.UploadedItemGroupImages?.SequenceEqual(other.UploadedItemGroupImages ?? new List<FileUpload>()) ?? true) &&
                   (this.AttributesAndValues?.SequenceEqual(other.AttributesAndValues ?? new List<AttributesAndValue>()) ?? true) &&
                   (this.VariantsList?.SequenceEqual(other.VariantsList ?? new List<VariantsList>()) ?? true);
        }
    }

    public class ItemLocation
    {
        public string LocationId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal? Price { get; set; } = null;
        public bool TrackInventory { get; set; } = false;
        public int? Quantity { get; set; }
        public int? ReorderPoint { get; set; }

        [IgnoreDataMember]
        public bool IsEditModeActive { get; set; } = false;
        [IgnoreDataMember]
        public string ErrorMsgForPrice { get; set; } = string.Empty;
        [IgnoreDataMember]
        public string ErrorMsgForTotalQuantity { get; set; } = string.Empty;

        public ItemLocationInfo ConvertToItemLocationInfo() 
        {   return new ItemLocationInfo
            {
                LocationId = this.LocationId,
                LocationName = this.Name,
                Price = this.Price,
                TrackInventory = this.TrackInventory,
                Quantity = this.Quantity,
                ReorderPoint = this.ReorderPoint
            };
        }
    }

    public class ModifiersGroupValidationFlag
    {
        public string GroupId { get; set; } = string.Empty;
        public bool IsErrorForModifierGroupName { get; set; } = false;
        public string ErrorForModifierGroupNameMsg { get; set; } = string.Empty;
        public bool IsErrorForModifierGroupDesc { get; set; } = false;
        public string ErrorForModifierGroupDescMsg { get; set; } = string.Empty;
        public List<ModifiersValidationFlag> modifiersValidationFlags { get; set; } = new List<ModifiersValidationFlag>();
    }

    public class ModifiersValidationFlag
    {
        public string ModifierId { get; set; } = string.Empty;
        public bool IsErrorForModifierName { get; set; } = false;
        public string IsErrorForModifierNameMsg { get; set; } = string.Empty;
        public List<OptionsValidationFlag> optionsValidationFlags { get; set; } = new List<OptionsValidationFlag>();
    }

    public class OptionsValidationFlag
    {
        public string OptionId { get; set; } = string.Empty;
        public bool IsErrorForOptionName { get; set; } = false;
        public string ErrorForOptionNameMsg { get; set; } = string.Empty;
        public bool IsErrorForOptionAmount { get; set; } = false;
        public string ErrorForOptionAmountMsg { get; set; } = string.Empty;
        public bool IsErrorForOptionMaxLength { get; set; } = false;
        public string ErrorForOptionMaxLength { get; set; } = string.Empty;
    }

    public class AttributesAndValue : IEquatable<AttributesAndValue>
    {
        public string? Id { get; set; }
        public string? AttributeName { get; set; }
        public List<string>? Values { get; set; }
        [IgnoreDataMember]
        public bool ErrorForAttribute { get; set; }
        [IgnoreDataMember]
        public string ErrorForAttributeMsg { get; set; } = string.Empty;
        [IgnoreDataMember]
        public bool ErrorForValue { get; set; }
        [IgnoreDataMember]
        public string ErrorForValueMsg { get; set; } = string.Empty;
        [IgnoreDataMember]
        public string AddedValue { get; set; } = string.Empty;

        public bool Equals(AttributesAndValue? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.AttributeName == this.AttributeName &&
                   (this.Values?.SequenceEqual(other.Values ?? new List<string>()) ?? other.Values == null);
        }

        public void ResetIgnoredValues()
        {
            this.ErrorForAttribute = false;
            this.ErrorForAttributeMsg = string.Empty;
            this.ErrorForValue = false;
            this.ErrorForValueMsg = string.Empty;
            this.AddedValue = string.Empty;
        }
    }

    public class Brand : IEquatable<Brand>
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }

        public bool Equals(Brand? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.Id == this.Id &&
                   other.Name == this.Name &&
                   other.Description == this.Description;
        }
    }

    public class Category : IEquatable<Category>
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }

        public bool Equals(Category? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.Id == this.Id &&
                   other.Name == this.Name &&
                   other.Description == this.Description;
        }
    }

    public class Merchant : IEquatable<Merchant>
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }

        public bool Equals(Merchant? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.Id == this.Id &&
                   other.Name == this.Name &&
                   other.Description == this.Description;
        }
    }

    public class SingleItemDetails : IEquatable<SingleItemDetails>
    {
        public string? SKU { get; set; }
        public bool IsTrackingInventory { get; set; } = false;
        public int? TotalQuantity { get; set; }
        public int? ReorderPoint { get; set; }
        public string? Barcode { get; set; }
        public string? BarcodeImageBase64 { get; set; }

        public bool Equals(SingleItemDetails? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.SKU == this.SKU &&
                   other.IsTrackingInventory == this.IsTrackingInventory &&
                   other.TotalQuantity == this.TotalQuantity &&
                   other.ReorderPoint == this.ReorderPoint &&
                   other.BarcodeImageBase64 == this.BarcodeImageBase64 &&
                   other.Barcode == this.Barcode;
        }
    }

    public class Unit : IEquatable<Unit>
    {
        public string? Id { get; set; }
        public string? Abbreviation { get; set; }
        public string? Name { get; set; } = "";
        public string? Description { get; set; }

        public bool Equals(Unit? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.Id == this.Id &&
                   other.Abbreviation == this.Abbreviation &&
                   other.Name == this.Name &&
                   other.Description == this.Description;
        }
    }

    public class VariantsList : ItemAttributeModel, IEquatable<VariantsList>
    {
        public string? VariantName { get; set; }
        public string? BarcodeImageBase64 { get; set; }
        public bool IsActive { get; set; } = true;
        public List<FileUpload>? UploadedVariantImages { get; set; }


        [IgnoreDataMember]
        public bool ErrorForSKU { get; set; }
        [IgnoreDataMember]
        public string ErrorForSKUMsg { get; set; } = string.Empty;
        [IgnoreDataMember]
        public bool ErrorForPrice { get; set; }
        [IgnoreDataMember]
        public string ErrorForPriceMsg { get; set; } = string.Empty;
        [IgnoreDataMember]
        public bool ErrorForTotalQuantity { get; set; }
        [IgnoreDataMember]
        public string ErrorForTotalQuantityMsg { get; set; } = string.Empty;
        [IgnoreDataMember]
        public bool ErrorForReorderPoint { get; set; }
        [IgnoreDataMember]
        public string ErrorForReorderPointMsg { get; set; } = string.Empty;
        [IgnoreDataMember]
        public bool IsErrorForProperBarcode = false;
        [IgnoreDataMember]
        public bool IsBarcodeFieldReadyOnly = false;
        [IgnoreDataMember]
        public string IsErrorForProperBarcodeMsg = string.Empty;

        public bool Equals(VariantsList? other)
        {
            if (other == null)
            {
                return false;
            }

            return other.VariantName == this.VariantName &&
                   (this.UploadedVariantImages?.SequenceEqual(other.UploadedVariantImages ?? new List<FileUpload>()) ?? other.UploadedVariantImages == null);
        }

        public void ResetIgnoredValues()
        {
            this.ErrorForSKU = false;
            this.ErrorForSKUMsg = string.Empty;
            this.ErrorForPrice = false;
            this.ErrorForPriceMsg = string.Empty;
            this.ErrorForTotalQuantity = false;
            this.ErrorForTotalQuantityMsg = string.Empty;
            this.ErrorForReorderPoint = false;
            this.ErrorForReorderPointMsg = string.Empty;
            this.IsErrorForProperBarcode = false;
            this.IsErrorForProperBarcodeMsg = string.Empty;
        }
    }

    public class Variant : IEquatable<Variant>
    {
        public string? Attribute { get; set; }
        public string? Value { get; set; }

        public bool Equals(Variant? other)
        {
            if (other == null)
            {
                return false;
            }
            return other.Attribute == this.Attribute &&
                   other.Value == this.Value;
        }
    }
}
