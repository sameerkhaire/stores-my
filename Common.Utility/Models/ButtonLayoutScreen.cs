namespace Common.Utility.Models
{
    public class ButtonLayoutScreen
    {
        public int Id { get; set; }
        public string ScreenId { get; set; }
        public List<string> CopyButtonsFrom { get; set; }
        public int Rows { get; set; }
        public int Columns { get; set; }
        public List<ButtonGridDetail> ButtonGridDetails { get; set; }
    }
}
