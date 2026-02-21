using StoreInterface.Models.Color;

namespace Common.Utility.Models
{
    public class DefaultButtonConfiguration
    {
        public readonly ColorModel FallbackTextColor = new() { Name = "#000000", Value = "Black" };

        public readonly ColorModel FallbackButtonColor = new() { Name = "#A4CCC8", Value = "Cool Teal" };

        public List<ButtonConfigDefaultValue> ButtonConfigDefaultValues { get; set; }

        public IReadOnlyCollection<ColorModel> Colors { get; set; }

        public ColorModel DefaultTextColor
        {
            get
            {
                var defaultTextColor = Colors.FirstOrDefault((model) => model.SortOrder == 10);
                return defaultTextColor ?? FallbackTextColor;
            }
        }
        public ColorModel DefaultButtonColor
        {
            get
            {
                var defaultButtonColor = Colors.FirstOrDefault((model) => model.SortOrder == 25);
                return defaultButtonColor ?? FallbackButtonColor;
            }
        }
    }
}
