using StoreInterface.Models.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Models
{
    public class ButtonClickContext : IEquatable<ButtonClickContext>
    {
        public ButtonConfigModel Button { get; set; }
        public ItemModel Item { get; set; }

        public bool Equals(ButtonClickContext? other)
        {
            if (other is null)
                return false;

            return EqualityComparer<ButtonConfigModel>.Default.Equals(Button, other.Button) &&
                   EqualityComparer<ItemModel>.Default.Equals(Item, other.Item);
        }

        public override bool Equals(object? obj) => Equals(obj as ButtonClickContext); 

        public override int GetHashCode()
        {
            return HashCode.Combine(Button, Item);
        }
    }

}
