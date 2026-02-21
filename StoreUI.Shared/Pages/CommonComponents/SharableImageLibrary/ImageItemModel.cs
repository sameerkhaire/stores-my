
namespace StoreUI.Pages.Pages.CommonComponents.SharableImageLibrary
{
    public class ImageItemModel
    {
        public string Url { get; set; }
        public string Name { get; set; }
        public long Size { get; set; }
        public string Type { get; set; }
        public bool IsSelected { get; set; }
        public bool IsLoading { get; set; } = true;
        public string ImageId { get; set; }
    }
}