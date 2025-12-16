using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace DnDParker.Core.Controller
{
    class TokenController
    {
        public static List<string> GetTokensFromGrids(Canvas canvas, string prefix)
        {
            return canvas.Children.OfType<Grid>()
                .Where(g => g.Tag != null && g.Tag.ToString().StartsWith(prefix))
                .Where(grid => grid.Children.OfType<Image>().Any(img => img.Source != null))
                .Select(grid => grid.Tag.ToString())
                .ToList();
        }
    }
}
