namespace Common.Utility.Models
{
    public class ButtonConfigurationListing
    {
        // ButtonLayoutListing myDeserializedClass = JsonConvert.DeserializeObject<Root>(myJsonResponse);
        public List<ButtonLayoutListing> ButtonLayoutListing { get; set; }
    }

    public class ButtonLayoutListing
    {
        public int Id { get; set; }
        public string ButtonLayoutName { get; set; }
        public string Description { get; set; }
        public List<int> Actions { get; set; }
        /*
         remove bleow params when integrating with db and real data.
         */
        public bool ShowImageOnButton { get; set; }
        public bool ShowPriceOnButton { get; set; }
        public bool ShowAdditionalInfoOnButton { get; set; }
        public bool ShowItemNameOnButton { get; set; }
        public bool ShowAddButtonTextOnButton { get; set; }
        //------------------------------------------------------------
        public ButtonLayoutScreenOverview ButtonLayoutScreenOverview { get; set; }
    }

    public class ButtonLayoutScreenOverview
    {
        public int Rows { get; set; }
        public int Columns { get; set; }
        public List<ButtonGridDetail> ButtonGridDetails { get; set; }
    }
}
