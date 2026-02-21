using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.Utility.Attributes
{
    /// <summary>
    /// Specifies that a parameter or property should be bound using the request query string.
    /// </summary>

    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    sealed public class ToHeader : Attribute, INameAttribute
    {
        public string? Name { get; set; }
    }
}
