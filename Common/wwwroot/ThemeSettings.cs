using MudBlazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common.wwwroot
{
    public class ThemeSettings
    {
        public static MudTheme GetTheme()
        {
            return new MudTheme
            {
                PaletteDark = new PaletteDark
                {
                    Primary = Colors.Blue.Default,
                    Secondary = Colors.Green.Accent4,
                    Background = "#f5f5f5", 
                    AppbarBackground = Colors.Blue.Darken1,
                    TextPrimary = Colors.Gray.Darken3,
                    TextSecondary = Colors.Gray.Darken1
                },
                Typography = new Typography
                {
                    H1 = new H1 { FontWeight = 700 },
                    H2 = new H2 { FontWeight = 700 },
                    H3 = new H3 { FontWeight = 700 },
                    H4 = new H4 { FontWeight = 700 },
                    H5 = new H5 { FontWeight = 700 },
                    H6 = new H6 { FontWeight = 700 },
                    Body1 = new Body1 { FontWeight = 400 },
                    Body2 = new Body2 { FontWeight = 400 }
                }
            };
        }
    }
}
