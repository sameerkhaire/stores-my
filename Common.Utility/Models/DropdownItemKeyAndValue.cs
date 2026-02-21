namespace Common.Utility.Models
{
    public class DropdownItemKeyAndValue
    {
        public int Id;
        public string? Name;

        public DropdownItemKeyAndValue(int id, string? categoryName)
        {
            Id = id;
            Name = categoryName;
        }
    }
}
