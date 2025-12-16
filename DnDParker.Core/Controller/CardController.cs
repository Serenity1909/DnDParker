using DnDParker.Core.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows;

namespace DnDParker.Core.Controller
{
    internal class CardController
    {
        private Dictionary<string, Dictionary<string, List<Card>>> cardCategories = new();
        private Dictionary<string, Dictionary<string, List<Card>>> GameAllCards = new();

        // Load the available cards into the list
        public (Dictionary<string, Dictionary<string, List<Card>>>, Dictionary<string, Dictionary<string, List<Card>>>, List<Card>) LoadAvailableCards(
            string selectedGameMode,
            bool isHiverEternelSelected,
            bool isForetInterditeSelected,
            bool newGame,
            int levelLoaded,
            List<Card> discardedCards,
            Dictionary<string, Dictionary<string, List<Card>>> cardCat,
            List<Card> discard)
        {
            string[] mainCategories = { "Base", "Eternal_winter", "Forbidden_forest" };
            string[] levelCards = { "1", "2", "3", "Special" };
            string[] subCategories = { "Weapon", "Spell", "Artefact", "Potion" };

            Dictionary<string, Dictionary<string, List<Card>>> cardCategories = new();
            Dictionary<string, Dictionary<string, List<Card>>> GameAllCards = new();

            foreach (var mainCategory in mainCategories)
            {
                if (mainCategory == "Eternal_winter" && !isHiverEternelSelected) continue;
                if (mainCategory == "Forbidden_forest" && !isForetInterditeSelected) continue;

                Dictionary<string, List<Card>> subCategoryDict = new();
                Dictionary<string, List<Card>> gameAllSubCategoryDict = new();

                foreach (var subCategory in subCategories)
                {
                    List<Card> gameAllCardsList = new();
                    List<Card> selectedCardsList = new();

                    foreach (var level in levelCards)
                    {
                        string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Cards", mainCategory, subCategory, level);

                        if (Directory.Exists(folderPath))
                        {
                            string[] imageFiles = Directory.GetFiles(folderPath, "*.png");
                            foreach (string file in imageFiles)
                            {
                                string fileName = Path.GetFileNameWithoutExtension(file);
                                Card card = new(fileName, file, subCategory, level);
                                gameAllCardsList.Add(card);
                            }
                        }
                    }

                    gameAllSubCategoryDict[subCategory] = new List<Card>(gameAllCardsList);

                    if (newGame)
                    {
                        selectedCardsList = selectedGameMode == "Hiver Éternel"
                            ? gameAllCardsList.Where(c => c.Level == "1" || c.Level == "2" || c.Level == "3").ToList()
                            : gameAllCardsList.Where(c => c.Level == "1").ToList();
                    }
                    else
                    {
                        selectedCardsList = gameAllCardsList
                        .Where(c => int.TryParse(c.Level, out int cardLevel) && cardLevel <= levelLoaded)
                        .ToList();
                    }
                    selectedCardsList = selectedCardsList.Where(c => !discardedCards.Any(dc => dc.Name == c.Name)).ToList();

                    subCategoryDict[subCategory] = selectedCardsList;
                }

                cardCategories[mainCategory] = subCategoryDict;
                GameAllCards[mainCategory] = gameAllSubCategoryDict;
            }

            if (!newGame && cardCat != null)
            {
                // 🔹 Réinitialiser cardCategories pour éviter toute donnée précédente
                cardCategories.Clear();

                // Ajouter les cartes de cardCat dans cardCategories
                foreach (var mainCategory in cardCat)
                {
                    if (!cardCategories.ContainsKey(mainCategory.Key))
                    {
                        cardCategories[mainCategory.Key] = new Dictionary<string, List<Card>>();
                    }

                    foreach (var subCategory in mainCategory.Value)
                    {
                        if (!cardCategories[mainCategory.Key].ContainsKey(subCategory.Key))
                        {
                            cardCategories[mainCategory.Key][subCategory.Key] = new List<Card>();
                        }

                        foreach (var card in subCategory.Value)
                        {
                            if (!cardCategories[mainCategory.Key][subCategory.Key].Any(c => c.Name == card.Name))
                            {
                                cardCategories[mainCategory.Key][subCategory.Key].Add(card);
                            }
                        }
                    }
                }

                // Ajouter les cartes de discard dans discardedCards
                if (discard != null)
                {
                    discardedCards.Clear();

                    foreach (var card in discard)
                    {
                        if (!discardedCards.Any(c => c.Name == card.Name))
                        {
                            discardedCards.Add(card);
                        }
                    }
                }
            }
            return (cardCategories, GameAllCards, discardedCards);
        }

        // Generic right-click handler
        public void Border_RightClick(object sender, MouseButtonEventArgs e, List<string> mainCategory, List<string> subCategories, List<string> levelCards, Dictionary<string, Dictionary<string, List<Card>>> cardCategories,
             Dictionary<string, Dictionary<string, List<Card>>> GameAllCards)
        {
            var contextMenu = new ContextMenu { Width = 260 };
            var searchBox = new TextBox { Margin = new Thickness(5), Width = 200 };
            var listBox = new ListBox { HorizontalAlignment = HorizontalAlignment.Stretch, Height = 300, Width = 200 };
            var Border_RightClickallCards = new List<Card>();

            foreach (var subMenu in mainCategory)
            {
                if (GameAllCards.ContainsKey(subMenu))
                {
                    foreach (var subCategory in subCategories)
                    {
                        if (GameAllCards[subMenu].ContainsKey(subCategory))
                        {
                            foreach (var level in levelCards)
                            {
                                var cardsForLevel = GameAllCards[subMenu][subCategory]
                                    .Where(card => card.Level == level)
                                    .ToList();
                                Border_RightClickallCards.AddRange(cardsForLevel);
                            }
                        }
                    }
                }
            }

            listBox.ItemsSource = Border_RightClickallCards;

            var itemTemplate = new DataTemplate(typeof(Card));
            var imageFactory = new FrameworkElementFactory(typeof(Image));
            imageFactory.SetBinding(Image.SourceProperty, new Binding("ImageSource"));
            imageFactory.SetValue(FrameworkElement.WidthProperty, 150.0);
            imageFactory.SetValue(FrameworkElement.HeightProperty, 100.0);

            var stackPanelFactory = new FrameworkElementFactory(typeof(StackPanel));
            stackPanelFactory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            stackPanelFactory.AppendChild(imageFactory);

            itemTemplate.VisualTree = stackPanelFactory;
            listBox.ItemTemplate = itemTemplate;

            listBox.SelectionChanged += (s, args) =>
            {
                var selectedCard = listBox.SelectedItem as Card;
                if (selectedCard != null)
                {
                    var grid = sender as Grid;
                    if (grid != null)
                    {
                        var imageControl = grid.Children.OfType<Image>().FirstOrDefault();
                        if (imageControl != null)
                        {
                            imageControl.Source = selectedCard.ImageSource;
                            imageControl.Tag = selectedCard.Category;
                        }
                        else
                        {
                            imageControl = new Image
                            {
                                Source = selectedCard.ImageSource,
                                Tag = selectedCard.Category
                            };
                            grid.Children.Add(imageControl);
                        }
                    }
                }
                contextMenu.IsOpen = false;
            };

            searchBox.TextChanged += (s, args) =>
            {
                var searchText = searchBox.Text.ToLower();
                var filteredCards = Border_RightClickallCards
                    .Where(card => card.Name.ToLower().Contains(searchText))
                    .ToList();
                listBox.ItemsSource = filteredCards;
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(searchBox);
            stackPanel.Children.Add(listBox);

            contextMenu.Items.Add(stackPanel);
            contextMenu.PlacementTarget = sender as UIElement;
            contextMenu.IsOpen = true;
        }

        public static Dictionary<string, string> GetCharacterCards(string characterName, Grid cardGrid, Grid bagpackGrid)
        {
            var cards = new Dictionary<string, string>();

            // Récupérer les cartes principales (Weapon, Artefact, Spell)
            foreach (var child in cardGrid.Children)
            {
                if (child is Grid grid)
                {
                    var image = grid.Children.OfType<Image>().FirstOrDefault();
                    string itemType = grid.Tag?.ToString(); // "Weapon", "Artefact", "Spell"

                    if (!string.IsNullOrEmpty(itemType))
                    {
                        string key = $"{characterName}_{itemType}";
                        cards[key] = image?.Source?.ToString() ?? "";
                    }
                }
            }

            // Récupérer les objets du sac à dos (Bagpack)
            int index = 1;
            foreach (var child in bagpackGrid.Children)
            {
                if (child is Grid grid)
                {
                    var image = grid.Children.OfType<Image>().FirstOrDefault();
                    string key = $"{characterName}_Bagpack_{index}";
                    cards[key] = image?.Source?.ToString() ?? "";
                    index++;
                }
            }

            return cards;
        }
    }
}
