using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models
{
    public class ButtonLayoutItem
    {
        public string ButtonLayoutName { get; set; }

        public string Description { get; set; }
        public List<int> Actions { get; set; }
        public bool ShowImage { get; set; } = false;
        public bool ShowPrice { get; set; } = false;
        public bool AdditionalInfo { get; set; } = false;
        public bool AddButton { get; set; } = false;
        public bool ItemName { get; set; } = false;

        public int Id { get; set; } = 0;
    }
}
