using DnDParker.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace DnDParker.Core.Controller
{
    internal class DragDropController
    {
        // Method to get the card from the category and image source
        public static Card GetCardFromCategory(string category, BitmapImage imageSource, Dictionary<string, Dictionary<string, List<Card>>> cardCategories)
        {
            foreach (var mainCategory in cardCategories.Values)
            {
                foreach (var subCategory in mainCategory.Values)
                {
                    var card = subCategory.FirstOrDefault(c => c.ImageSource != null && c.ImageSource.UriSource == imageSource.UriSource);
                    if (card != null)
                    {
                        return card;
                    }
                }
            }
            return null;
        }

        public void RemoveCardFromCategories(Card card, Dictionary<string, Dictionary<string, List<Card>>> cardCategories)
        {
            foreach (var mainCategory in cardCategories.Keys.ToList()) // Use ToList to avoid modifying the collection during iteration
            {
                foreach (var subCategory in cardCategories[mainCategory].Keys.ToList())
                {
                    if (cardCategories[mainCategory][subCategory].Contains(card))
                    {
                        cardCategories[mainCategory][subCategory].Remove(card);

                        return;
                    }
                }
            }
        }
    }
}
