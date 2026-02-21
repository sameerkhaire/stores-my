using Common.Utility.Models.ScreenLayoutModels;

namespace Common.Utility.Extensions.ScreenLayout;

public static class ScreenLayoutExtensions
{
    public static void Update(this ScreenLayoutDetailsModel target, ScreenLayoutDetailsModel source)
    {
        if (target is null || source is null)
            return;

        target.WidgetName = source.WidgetName;
        target.WidgetImage = source.WidgetImage;
        target.CartObj = source.CartObj;
        target.ItemListObj = source.ItemListObj;
        target.PageNavigationObj = source.PageNavigationObj;
        target.HeaderObj = source.HeaderObj;
        target.TextObj = source.TextObj;
        target.UploadedMediaId = source.UploadedMediaId;
        target.IsItemSelected = source.IsItemSelected;
        target.Identifier = source.Identifier;
        target.IsMerged = source.IsMerged;
        target.Height = source.Height;
        target.Width = source.Width;
        target.LayoutSwitchModel = source.LayoutSwitchModel;
    }
}