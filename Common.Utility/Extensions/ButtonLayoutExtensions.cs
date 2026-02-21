using Common.Utility.Models;
using StoreInterface.Models.Screen;

namespace Common.Utility.Extensions;

public static class ButtonLayoutExtensions
{
    public static ButtonLayoutDetailModel ToButtonLayoutDetailModel(this ButtonLayoutModel<ButtonLayoutConfigModel> buttonLayout)
    {
        return new ButtonLayoutDetailModel
        {
            ButtonLayoutId = buttonLayout.ButtonLayoutId,
            Name = buttonLayout.Name,
            Description = buttonLayout.Description,
            Active = buttonLayout.Active,
            TenantId = buttonLayout.TenantId,
            TenantName = buttonLayout.TenantName,
            LayoutData = buttonLayout.LayoutData
        };
    }
    
    public static ButtonLayoutModel<ButtonLayoutConfigModel> ToApiModel(this ButtonLayoutDetailModel buttonLayout)
    {
        return new ButtonLayoutModel<ButtonLayoutConfigModel>
        {
            ButtonLayoutId = buttonLayout.ButtonLayoutId,
            Name = buttonLayout.Name,
            Description = buttonLayout.Description,
            Active = buttonLayout.Active,
            TenantId = buttonLayout.TenantId,
            TenantName = buttonLayout.TenantName,
            LayoutData = buttonLayout.LayoutData
        };
    }
}