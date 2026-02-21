using StoreInterface.Models.Common;

namespace Common.Utility.Extensions;

public static class Common
{
    public static string ToFullAddress(this AddressModel address)
    {
        return string.Join(", ",
            new[]
            {
                address.Address1, address.Address2, address.City, address.State, address.PostalCode, address.Country,
            }.Where(s => !string.IsNullOrWhiteSpace(s))).Trim();
    }

    public static string ToFullName(this AddressModel address)
    {
        return $"{address.FirstName} {address.LastName}".Trim();
    }
}