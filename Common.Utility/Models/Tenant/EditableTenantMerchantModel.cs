using StoreInterface.Models.Tenant;

namespace Common.Utility.Models.Tenant;

/// <summary>
/// Represents an editable tenant merchant model, including edit mode state and validation error messages.
/// </summary>
public class EditableTenantMerchantModel : IEquatable<EditableTenantMerchantModel>
{
    /// <summary>
    /// Gets or sets the tenant merchant data.
    /// </summary>
    public TenantMerchantModel TenantMerchant { get; set; } = new TenantMerchantModel
    {
        Active = true,
        TriPosConfig = new(),
    };

    /// <summary>
    /// Gets or sets a value indicating whether the model is in edit mode.
    /// </summary>
    public bool IsInEditMode { get; set; } = false;

    /// <summary>
    /// Gets or sets the error text for the merchant key.
    /// </summary>
    public string MerchantKeyErrorText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error text for the merchant name.
    /// </summary>
    public string MerchantNameErrorText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error text for the Account Id.
    /// </summary>
    public string AccountIdErrorText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error text for the Account Tokem.
    /// </summary>
    public string AccountTokenErrorText { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the error text for the Acceptor Id.
    /// </summary>
    public string AcceptorIdErrorText { get; set; } = string.Empty;

    /// <summary>
    /// Toggles the edit mode state.
    /// </summary>
    public void ToggleEditMode()
    {
        IsInEditMode = !IsInEditMode;
    }

    /// <summary>
    /// Clears all error text properties for the merchant model.
    /// </summary>
    public void ClearErrors()
    {
        AccountIdErrorText = string.Empty;
        AcceptorIdErrorText = string.Empty;
        MerchantKeyErrorText = string.Empty;
        MerchantNameErrorText = string.Empty;
        AccountTokenErrorText = string.Empty;
    }

    /// <summary>
    /// Validates the TriPos configuration. If all TriPos fields are empty, sets TriPosConfig to null.
    /// </summary>
    public void ValidateTriPosConfig()
    {
        var triPosConfig = TenantMerchant.TriPosConfig;
        if (string.IsNullOrEmpty(triPosConfig?.AccountId) &&
            string.IsNullOrEmpty(triPosConfig?.AcceptorId) &&
            string.IsNullOrEmpty(triPosConfig?.AccountToken))
        {
            TenantMerchant.TriPosConfig = null;
        }
    }

    /// <summary>
    /// Determines whether the specified <see cref="EditableTenantMerchantModel"/> is equal to the current instance.
    /// </summary>
    /// <param name="other">The other <see cref="EditableTenantMerchantModel"/> to compare with.</param>
    /// <returns><c>true</c> if the specified object is equal to the current instance; otherwise, <c>false</c>.</returns>
    public bool Equals(EditableTenantMerchantModel? other)
    {
        if (other is null)
            return false;

        return
            IsInEditMode == other.IsInEditMode &&
            string.Equals(MerchantKeyErrorText, other.MerchantKeyErrorText, StringComparison.Ordinal) &&
            string.Equals(MerchantNameErrorText, other.MerchantNameErrorText, StringComparison.Ordinal) &&
            string.Equals(AccountIdErrorText, other.AccountIdErrorText, StringComparison.Ordinal) &&
            string.Equals(AccountTokenErrorText, other.AccountTokenErrorText, StringComparison.Ordinal) &&
            string.Equals(AcceptorIdErrorText, other.AcceptorIdErrorText, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.TenantId, other.TenantMerchant.TenantId, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.TenantMerchantId, other.TenantMerchant.TenantMerchantId, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.MerchantKey, other.TenantMerchant.MerchantKey, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.MerchantName, other.TenantMerchant.MerchantName, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.OrganizationName, other.TenantMerchant.OrganizationName, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.OrganizationKey, other.TenantMerchant.OrganizationKey, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.EntityName, other.TenantMerchant.EntityName, StringComparison.Ordinal) &&
            string.Equals(TenantMerchant.EntityKey, other.TenantMerchant.EntityKey, StringComparison.Ordinal) &&
            (TenantMerchant.TriPosConfig != null 
                ? (
                    string.Equals(TenantMerchant.TriPosConfig.AccountId, other.TenantMerchant.TriPosConfig?.AccountId, StringComparison.Ordinal) &&
                    string.Equals(TenantMerchant.TriPosConfig.AcceptorId, other.TenantMerchant.TriPosConfig?.AcceptorId, StringComparison.Ordinal) &&
                    string.Equals(TenantMerchant.TriPosConfig.AccountToken, other.TenantMerchant.TriPosConfig?.AccountToken, StringComparison.Ordinal)) 
                : true) &&
            TenantMerchant.Default == other.TenantMerchant.Default &&
            TenantMerchant.Active == other.TenantMerchant.Active &&
            string.Equals(TenantMerchant.TenantMerchantId, other.TenantMerchant.TenantMerchantId, StringComparison.Ordinal);
    }
}
