using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace D_D_Parker
{
    public partial class InGame : Window
    {
        public bool IsMorkhanSelected { get; private set; }
        public bool IsElwickSelected { get; private set; }
       
        private MediaPlayer mediaPlayer = new MediaPlayer();

        private Dictionary<string, Dictionary<string, List<Card>>> cardCategories = new Dictionary<string, Dictionary<string, List<Card>>>(); // Dictionnaire des cartes disponible en jeu
        private Dictionary<string, Dictionary<string, List<Card>>> GameAllCards = new Dictionary<string, Dictionary<string, List<Card>>>(); // Dictionnaire de toute les carte
        private DateTime lastClickTime = DateTime.MinValue;
        private const int DoubleClickThreshold = 500;

        private List<Card> discardedCards = new List<Card>();

        private Point _mousePosition;
        private bool _isDragging = false;
        private Image _draggedImage = null;

        private Window cardWindow;

        public InGame(bool isMorkhanSelected, bool isElwickSelected)
        {
            InitializeComponent();

            IsMorkhanSelected = isMorkhanSelected;
            IsElwickSelected = isElwickSelected;

            mediaPlayer.Open(new Uri(@"Resources/Music/InGameMusic.mp3", UriKind.Relative));
            mediaPlayer.Play();

            LoadAvailableCards(); // Charger les cartes disponibles

            if (!IsMorkhanSelected)
            {
                CardsMorkhan.Visibility = Visibility.Collapsed;
                BagpackMorkhan.Visibility = Visibility.Collapsed;
                PaperMorkhan.Visibility = Visibility.Collapsed;
            }
            if (!isElwickSelected)
            {
                CardsElwick.Visibility = Visibility.Collapsed;
                BagpackElwick.Visibility = Visibility.Collapsed;
                PaperElwick.Visibility = Visibility.Collapsed;
            }
        }

        // CARD GESTION ---------------------------------------------------------------------------------------
        // Charger les cartes disponibles dans la liste
        private void LoadAvailableCards()
        {
            string[] mainCategories = { "Base", "Eternal_winter", "Forbidden_forest" };
            string[] subCategories = { "Weapon", "Spell", "Artefact", "Potion" };

            foreach (var mainCategory in mainCategories)
            {
                Dictionary<string, List<Card>> subCategoryDict = new Dictionary<string, List<Card>>();
                Dictionary<string, List<Card>> gameAllSubCategoryDict = new Dictionary<string, List<Card>>();

                foreach (var subCategory in subCategories)
                {
                    string folderPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Cards", mainCategory, subCategory);
                    List<Card> cardList = new List<Card>();

                    if (Directory.Exists(folderPath))
                    {
                        string[] imageFiles = Directory.GetFiles(folderPath, "*.png");
                        foreach (string file in imageFiles)
                        {
                            string fileName = System.IO.Path.GetFileNameWithoutExtension(file);
                            cardList.Add(new Card(fileName, file, subCategory));
                        }
                    }

                    // Cloner la liste de cartes
                    subCategoryDict[subCategory] = new List<Card>(cardList);
                    gameAllSubCategoryDict[subCategory] = new List<Card>(cardList);
                }

                cardCategories[mainCategory] = subCategoryDict;
                GameAllCards[mainCategory] = gameAllSubCategoryDict;
            }
        }

        // Gestionnaire générique de clic droit
        private void Border_RightClick(object sender, MouseButtonEventArgs e, List<string> mainCategory, List<string> subCategories)
        {
            // Créer un menu contextuel
            var contextMenu = new ContextMenu { Width = 260};

            // Créer une TextBox pour la recherche
            var searchBox = new TextBox { Margin = new Thickness(5), Width = 200};

            // Créer une ListBox pour afficher les cartes
            var listBox = new ListBox { HorizontalAlignment = HorizontalAlignment.Stretch, Height = 300, Width = 200};

            // Créer une liste pour stocker toutes les cartes à afficher
            var Border_RightClickallCards = new List<Card>();

            foreach (var subMenu in mainCategory)
            {
                // Ajouter les cartes de chaque sous-catégorie à la liste
                foreach (var subCategory in subCategories)
                {
                    if (GameAllCards[subMenu].ContainsKey(subCategory))
                    {
                        Border_RightClickallCards.AddRange(GameAllCards[subMenu][subCategory]);
                    }
                }
            }

            // Définir la source des items de la ListBox avec la liste combinée de cartes
            listBox.ItemsSource = Border_RightClickallCards;

            // Définir le modèle de données pour afficher l'image
            var itemTemplate = new DataTemplate(typeof(Card));

            // Créer une Image pour chaque carte dans la ListBox
            var imageFactory = new FrameworkElementFactory(typeof(Image));
            imageFactory.SetBinding(Image.SourceProperty, new Binding("ImageSource"));
            imageFactory.SetValue(FrameworkElement.WidthProperty, 150.0);
            imageFactory.SetValue(FrameworkElement.HeightProperty, 100.0);

            // Créer un StackPanel pour contenir l'image
            var stackPanelFactory = new FrameworkElementFactory(typeof(StackPanel));
            stackPanelFactory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal); // Alignement horizontal
            stackPanelFactory.AppendChild(imageFactory); // Ajouter l'image au StackPanel

            // Assigner le StackPanel comme contenu du DataTemplate
            itemTemplate.VisualTree = stackPanelFactory;

            // Appliquer le modèle à la ListBox
            listBox.ItemTemplate = itemTemplate;

            // Définir un événement pour le clic sur une carte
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
                            imageControl.Tag = selectedCard.Category; // Stocker la catégorie dans le Tag
                        }
                        else
                        {
                            imageControl = new Image
                            {
                                Source = selectedCard.ImageSource,
                                Stretch = Stretch.UniformToFill,
                                Tag = selectedCard.Category // Stocker la catégorie dans le Tag
                            };
                            grid.Children.Add(imageControl);
                        }
                    }
                }
                contextMenu.IsOpen = false;
            };

            // Ajouter un événement de saisie pour filtrer les cartes
            searchBox.TextChanged += (s, args) =>
            {
                var searchText = searchBox.Text.ToLower();
                var filteredCards = Border_RightClickallCards
                    .Where(card => card.Name.ToLower().Contains(searchText))
                    .ToList();
                listBox.ItemsSource = filteredCards;
            };

            // Créer un StackPanel pour contenir la barre de recherche et la ListBox
            var stackPanel = new StackPanel();
            stackPanel.Children.Add(searchBox);
            stackPanel.Children.Add(listBox);

            // Ajouter StackPanel au menu contextuel
            contextMenu.Items.Add(stackPanel);

            // Ouvrir le menu contextuel à la position du Border
            contextMenu.PlacementTarget = sender as UIElement;
            contextMenu.IsOpen = true;
        }

        // Pour chaque Border, utilisez la méthode générique
        private void Border_RightClick_Weapon(object sender, MouseButtonEventArgs e)
        {
            // Créer une liste des types de cartes
            var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter"};

            Border_RightClick(sender, e, cardTypesMenu, new List<string> { "Weapon" });
        }

        private void Border_RightClick_Spell(object sender, MouseButtonEventArgs e)
        {
            // Créer une liste des types de cartes
            var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter" };

            Border_RightClick(sender, e, cardTypesMenu, new List<string> { "Spell" });
        }

        private void Border_RightClick_Artefact(object sender, MouseButtonEventArgs e)
        {
            // Créer une liste des types de cartes
            var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter" };

            Border_RightClick(sender, e, cardTypesMenu, new List<string> { "Artefact" });
        }

        private void Border_RightClick_Bagpack(object sender, MouseButtonEventArgs e)
        {
            // Créer une liste des types de cartes
            var cardTypes = new List<string> { "Weapon", "Spell", "Artefact", "Potion" };
            var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter" };

            // Passer la liste complète à la méthode Border_RightClick
            Border_RightClick(sender, e, cardTypesMenu, cardTypes);
        }

        // Add new card ---------------------------------------------------------------------------------------
        private void ShowRandomCard(object sender, RoutedEventArgs e)
        {
            // Sélectionner une carte aléatoire
            Random rand = new Random();
            var ShowRandomCardallCards = new List<Card>();

            foreach (var mainCategory in cardCategories.Keys)
            {
                foreach (var subCategory in cardCategories[mainCategory].Keys)
                {
                    ShowRandomCardallCards.AddRange(cardCategories[mainCategory][subCategory]);
                }
            }

            if (ShowRandomCardallCards.Count == 0)
            {
                MessageBox.Show("Aucune carte disponible !");
                return;
            }

            Card randomCard = ShowRandomCardallCards[rand.Next(ShowRandomCardallCards.Count)];

            // Création de la fenêtre popup
            cardWindow = new Window
            {
                Width = 300,
                Height = 350,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Title = "Carte Aléatoire",
                Topmost = true,
                Background = Brushes.Gray,
                AllowsTransparency = true,
                WindowStyle = WindowStyle.None
            };

            // Création de l'image de la carte
            Image cardImage = new Image
            {
                Source = new BitmapImage(new Uri(randomCard.ImagePath)),
                Width = 300,
                Height = 200,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 60, 0, 0)
            };

            // Appliquer une rotation de 90° vers la droite à la fenêtre
            RotateTransform rotateTransform = new RotateTransform(90);

            // Appliquer cette rotation à l'image de la carte
            cardImage.RenderTransform = rotateTransform;
            cardImage.RenderTransformOrigin = new Point(0.5, 0.5);

            // Activer le drag & drop sur la carte générée
            cardImage.MouseLeftButtonDown += (s, args) =>
            {
                if (args.LeftButton == MouseButtonState.Pressed)
                {
                    // Créer l'objet de données pour le drag-and-drop
                    DataObject data = new DataObject();
                    data.SetData(typeof(BitmapImage), cardImage.Source);
                    data.SetData(typeof(Image), cardImage);
                    data.SetData(typeof(string), randomCard.Category);

                    // Démarrer le drag-and-drop
                    DragDrop.DoDragDrop(cardImage, data, DragDropEffects.Move);
                }
            };

            // Créer le bouton pour fermer la fenêtre
            Button closeButton = new Button
            {
                Content = "Fermer",
                Width = 100,
                Height = 30,
                Margin = new Thickness(0, 60, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            closeButton.Click += (s, args) =>
            {
                // Fermer la fenêtre quand le bouton est cliqué
                cardWindow.Close();
            };

            // Ajouter l'image et le bouton à un StackPanel
            StackPanel panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            panel.Children.Add(cardImage);
            panel.Children.Add(closeButton);

            // Assigner le StackPanel à la fenêtre
            cardWindow.Content = panel;

            // Afficher la fenêtre
            cardWindow.ShowDialog();
        }

        private void RemoveCardFromCategories(Card card)
        {
            foreach (var mainCategory in cardCategories.Keys.ToList()) // Utiliser ToList pour éviter la modification en cours d'itération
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

        // Recover card from discard pile ---------------------------------------------------------------------
        private void DiscardPile_Click(object sender, RoutedEventArgs e)
        {
            // Créer un menu contextuel
            var contextMenu = new ContextMenu { Width = 260 };

            // Créer une TextBox pour la recherche
            var searchBox = new TextBox { Margin = new Thickness(5), Width = 200 };

            // Créer une ListBox pour afficher les cartes défaussées
            var listBox = new ListBox { HorizontalAlignment = HorizontalAlignment.Stretch, Height = 300, Width = 200 };

            // Assigner la liste de cartes défaussées comme source
            listBox.ItemsSource = discardedCards;

            // Définir le modèle de données pour afficher l'image
            var itemTemplate = new DataTemplate(typeof(Card));

            // Créer une Image pour chaque carte dans la ListBox
            var imageFactory = new FrameworkElementFactory(typeof(Image));
            imageFactory.SetBinding(Image.SourceProperty, new Binding("ImageSource"));
            imageFactory.SetValue(FrameworkElement.WidthProperty, 150.0);
            imageFactory.SetValue(FrameworkElement.HeightProperty, 100.0);

            // Créer un StackPanel pour contenir l'image
            var stackPanelFactory = new FrameworkElementFactory(typeof(StackPanel));
            stackPanelFactory.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            stackPanelFactory.AppendChild(imageFactory);

            // Assigner le StackPanel comme contenu du DataTemplate
            itemTemplate.VisualTree = stackPanelFactory;
            listBox.ItemTemplate = itemTemplate;

            // Définir un événement de sélection d'une carte
            listBox.SelectionChanged += (s, args) =>
            {
                if (listBox.SelectedItem is Card selectedCard)
                {
                    // Démarrer le drag & drop
                    DataObject data = new DataObject();

                    // Créez une instance Image basée sur l'ImageSource de la carte
                    Image selectedImage = new Image
                    {
                        Source = selectedCard.ImageSource, // Assurez-vous que selectedCard.ImageSource est bien une BitmapImage
                        Width = 150,  // Vous pouvez ajuster la taille comme vous voulez
                        Height = 100,
                        Tag = "DiscardPile"
                    };

                    // Ajoutez les données au DataObject
                    data.SetData(typeof(BitmapImage), selectedCard.ImageSource);
                    data.SetData(typeof(Image), selectedImage);  // Ajoutez l'instance Image
                    data.SetData(typeof(string), selectedCard.Category);

                    DragDrop.DoDragDrop(listBox, data, DragDropEffects.Move);

                    // Fermer le menu contextuel après l'opération de drag & drop
                    contextMenu.IsOpen = false;
                }
            };

            // Ajouter un événement de recherche
            searchBox.TextChanged += (s, args) =>
            {
                var searchText = searchBox.Text.ToLower();
                var filteredCards = discardedCards.Where(c => c.Name.ToLower().Contains(searchText)).ToList();
                listBox.ItemsSource = filteredCards;
            };

            // Ajouter les éléments au menu contextuel
            var stackPanel = new StackPanel();
            stackPanel.Children.Add(searchBox);
            stackPanel.Children.Add(listBox);
            contextMenu.Items.Add(stackPanel);

            // Afficher le menu contextuel
            contextMenu.PlacementTarget = sender as UIElement;
            contextMenu.IsOpen = true;
        }

        // DRAG AND DROP CARD -------------------------------------------------------------------------------------
        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var imageControl = sender as Image;
            if (imageControl != null)
            {
                // Gérer le double-clic pour afficher l'image en grand
                if (e.ClickCount == 2)
                {
                    PopupImage.Source = imageControl.Source; // Copier l'image dans le popup
                    ImagePopup.Visibility = Visibility.Visible; // Afficher le popup

                    // Rotation de 90°
                    RotateTransform rotateTransform = new RotateTransform(90);
                    PopupImage.RenderTransform = rotateTransform;
                    PopupImage.RenderTransformOrigin = new Point(0.5, 0.5); // Centre de rotation

                    // Réagir au changement de taille du Grid parent pour ajuster dynamiquement l'image
                    ImagePopup.SizeChanged += (s, ev) =>
                    {
                        double gridWidth = ImagePopup.ActualWidth;
                        double gridHeight = ImagePopup.ActualHeight;

                        if (gridWidth > 0 && gridHeight > 0)
                        {
                            // Inverser largeur et hauteur pour correspondre à la rotation
                            PopupImage.Width = gridHeight;
                            PopupImage.Height = gridWidth;
                        }
                    };

                    return; // Empêcher le drag-and-drop après un double-clic
                }

                BitmapImage bitmapImage = null;

                if (imageControl.Source is BitmapImage)
                {
                    bitmapImage = imageControl.Source as BitmapImage;
                }
                else if (imageControl.Source is BitmapSource bitmapSource)
                {
                    // Convertir en BitmapImage si ce n'est pas déjà le cas
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        BitmapEncoder encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(bitmapSource));
                        encoder.Save(memoryStream);
                        memoryStream.Position = 0;
                        bitmapImage = new BitmapImage();
                        bitmapImage.BeginInit();
                        bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                        bitmapImage.StreamSource = memoryStream;
                        bitmapImage.EndInit();
                    }
                }

                if (bitmapImage != null)
                {
                    var parentGrid = VisualTreeHelper.GetParent(imageControl) as Grid;
                    if (parentGrid != null)
                    {
                        DataObject data = new DataObject();
                        data.SetData(typeof(BitmapImage), bitmapImage);
                        data.SetData(typeof(Image), imageControl); // Stocker l'Image
                        data.SetData(typeof(string), imageControl.Tag); // Stocker la catégorie

                        DragDrop.DoDragDrop(imageControl, data, DragDropEffects.Move);
                    }
                }
            }
        }

        private void Grid_DragOver(object sender, DragEventArgs e)
        {
            var targetGrid = sender as Grid;
            if (targetGrid == null) return;

            string targetCategory = targetGrid.Tag as string;
            string draggedCategory = e.Data.GetData(typeof(string)) as string;

            // Autoriser le drop uniquement si la catégorie correspond ou si c'est un bagpack
            if (targetCategory == "Bagpack" || targetCategory == draggedCategory)
            {
                e.Effects = DragDropEffects.Move;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        private void Grid_Drop(object sender, DragEventArgs e)
        {
            var draggedImageSource = e.Data.GetData(typeof(BitmapImage)) as BitmapImage;
            var draggedImage = e.Data.GetData(typeof(Image)) as Image;
            var draggedCategory = e.Data.GetData(typeof(string)) as string;
            var targetGrid = sender as Grid;

            if (draggedImageSource == null || draggedImage == null || targetGrid == null)
            {
                return;
            }

            string targetCategory = targetGrid.Tag as string;

            // Vérifier si la catégorie correspond (ou si c'est un Bagpack)
            if (targetCategory != "Bagpack" && targetCategory != draggedCategory)
            {
                return;
            }

            var targetImage = targetGrid.Children.OfType<Image>().FirstOrDefault();

            if (targetImage == null) // Si aucun contrôle Image n'existe encore
            {
                targetImage = new Image { Stretch = Stretch.UniformToFill };
                targetGrid.Children.Add(targetImage);
            }

            if (targetImage.Source == null) // Vérifier si l'image est vide (Bagpack vide)
            {
                // Déplacer l'image vers la nouvelle grille
                targetImage.Source = draggedImageSource;
                targetImage.Tag = draggedCategory;

                // Supprimer l'image de la grille source
                draggedImage.Source = null;

                // Si la carte vient de la pile de défausse, supprimer la carte de la défausse
                if (draggedImage.Tag as string == "DiscardPile")
                {
                    var cardToRemove = discardedCards.FirstOrDefault(c => c.ImageSource == draggedImageSource);
                    if (cardToRemove != null)
                    {
                        discardedCards.Remove(cardToRemove);
                    }
                }
                else
                {
                    // Associer une carte avec l'image source
                    var cardToRemove = GetCardFromCategory(draggedCategory, draggedImageSource);
                    if (cardToRemove != null)
                    {
                        RemoveCardFromCategories(cardToRemove);
                        cardWindow.Close();
                    }
                }
            }
            else // Si la grille cible est déjà occupée, on échange les cartes
            {
                // Vérifier si l'image vient de la pile de défausse
                if (draggedImage.Tag as string == "DiscardPile")
                {
                    return;
                }

                var tempSource = targetImage.Source;
                var tempCategory = targetImage.Tag as string;

                var sourceGrid = VisualTreeHelper.GetParent(draggedImage) as Grid;
                if (sourceGrid == null)
                    return;

                string sourceCategory = sourceGrid.Tag as string;

                // Vérifier si l'ancienne carte peut retourner dans son emplacement d'origine
                if (sourceCategory != "Bagpack" && sourceCategory != tempCategory)
                    return;

                // Effectuer l'échange
                targetImage.Source = draggedImageSource;
                targetImage.Tag = draggedCategory;

                draggedImage.Source = tempSource;
                draggedImage.Tag = tempCategory;
            }
        }

        // Méthode pour obtenir la carte à partir de la catégorie et de l'image source
        private Card GetCardFromCategory(string category, BitmapImage imageSource)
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

        private void ClearImage_Click(object sender, RoutedEventArgs e)
        {
            // Récupérer le bouton qui a été cliqué
            var button = sender as Button;
            if (button != null)
            {
                // Trouver le Grid parent du bouton
                var parentGrid = VisualTreeHelper.GetParent(button) as Grid;
                if (parentGrid != null)
                {
                    // Trouver l'Image dans le même Grid
                    var image = parentGrid.Children.OfType<Image>()
                                  .FirstOrDefault(img => img.Source != null);

                    if (image != null)
                    {
                        // Vérifier si la source est un BitmapImage
                        string imagePath = null;

                        if (image.Source is BitmapImage bitmapImage)
                        {
                            // Si c'est déjà un BitmapImage, obtenir l'URI
                            imagePath = bitmapImage.UriSource?.ToString();
                            // Normaliser le chemin pour ne garder que la partie après "Resources"
                            if (!string.IsNullOrEmpty(imagePath))
                            {
                                int index = imagePath.IndexOf("Resources", StringComparison.OrdinalIgnoreCase);
                                if (index >= 0)
                                {
                                    imagePath = imagePath.Substring(index);
                                }
                            }
                        }
                        else
                        {
                            // Sinon, récupérer la source sous forme de chaîne
                            string relativePath = image.Source.ToString();

                            if (relativePath.StartsWith("pack://application:,,,")) // Ressource embarquée
                            {
                                Uri imageUri = new Uri(relativePath, UriKind.Absolute);
                                string relativeFilePath = imageUri.AbsolutePath;
                                imagePath = relativeFilePath.Substring(relativeFilePath.IndexOf("Resources")); // Garder uniquement le chemin relatif à partir de Resources
                            }
                        }

                        // Si le chemin d'image est valide, rechercher la carte correspondante
                        if (!string.IsNullOrEmpty(imagePath))
                        {
                            // Récupérer toutes les cartes disponibles à partir de GameAllCards
                            var allCardsList = GameAllCards.Values
                                .SelectMany(mainCategory => mainCategory.Values)
                                .SelectMany(subCategory => subCategory)
                                .ToList();

                            // Normaliser les chemins des images dans allCardsList pour correspondre aux chemins système
                            var normalizedCardsList = allCardsList.Select(card =>
                            {
                                // Convertir l'ImagePath de chaque carte en chemin relatif à partir de Resources
                                string normalizedPath = card.ImagePath;
                                if (normalizedPath.StartsWith("/"))
                                {
                                    normalizedPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Cards", normalizedPath.TrimStart('/').Replace("%20", " "));
                                }
                                normalizedPath = normalizedPath.Substring(normalizedPath.IndexOf("Resources")); // Garder uniquement le chemin relatif à partir de Resources
                                normalizedPath = normalizedPath.Replace("\\", "/"); // Remplacer les \ par / pour uniformiser les chemins
                                return new { card, normalizedPath };
                            }).ToList();

                            // Normaliser le chemin de l'image pour qu'il utilise des /
                            imagePath = imagePath.Replace("\\", "/"); // Remplacer les \ par / pour uniformiser les chemins

                            // Rechercher la carte correspondante en fonction du chemin normalisé
                            var cardToDiscard = normalizedCardsList.FirstOrDefault(c => imagePath.EndsWith(c.normalizedPath, StringComparison.OrdinalIgnoreCase))?.card;

                            if (cardToDiscard != null)
                            {
                                // Ajouter la carte à la défausse
                                discardedCards.Add(cardToDiscard);

                                // Supprimer l'image affichée
                                image.Source = null;
                            }
                            else
                            {
                                MessageBox.Show("Aucune carte correspondante trouvée.");
                            }
                        }
                    }
                }
            }
        }

        // DRAG AND DROP TOKEN -----------------------------------------------------------------------------------------
        private void Image_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
            {
                var imageControl = sender as Image;
                if (imageControl != null)
                {
                    var parentGrid = VisualTreeHelper.GetParent(imageControl) as Grid;
                    if (parentGrid != null)
                    {
                        DataObject data = new DataObject();
                        data.SetData(typeof(Image), imageControl); // Stocker l'Image

                        DragDrop.DoDragDrop(imageControl, data, DragDropEffects.Move);
                    }
                }
            }

        private void Grid_Drop_Token(object sender, DragEventArgs e)
        {
            var draggedImage = e.Data.GetData(typeof(Image)) as Image;
            var targetGrid = sender as Grid;

            if (draggedImage == null || targetGrid == null)
            {
                return;
            }

            // Vérifier si le parent de draggedImage est bien un Grid
            var draggedGrid = VisualTreeHelper.GetParent(draggedImage) as Grid;

            // Si draggedGrid est null, sortir de la méthode
            if (draggedGrid == null)
            {
                return;
            }

            // Vérifier si les Tag des Grids source et cible sont identiques
            if (draggedGrid.Tag.ToString() != targetGrid.Tag.ToString())
            {
                return;
            }

            var targetImage = targetGrid.Children.OfType<Image>().FirstOrDefault();

            if (targetImage == null) // Si aucun contrôle Image n'existe encore
            {
                targetImage = new Image { Stretch = Stretch.UniformToFill };
                targetGrid.Children.Add(targetImage);
            }

            // Vérifier que le Tag de la grille source et de la grille cible sont identiques ou sont égaux à "Bagpack"
            if (targetImage.Source == null &&
                (draggedGrid.Tag.ToString() == targetGrid.Tag.ToString() || draggedGrid.Tag.ToString() == "Bagpack"))
            {
                // Déplacer l'image vers la nouvelle grille
                targetImage.Source = draggedImage.Source;

                // Supprimer l'image de la grille source
                draggedImage.Source = null;
            }
        }


        private void Grid_DragOver_Token(object sender, DragEventArgs e)
        {
            // On permet simplement de déplacer l'image sans conditions supplémentaires
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        // SETTING ----------------------------------------------------------------------------------------------------
        // Ouvre un menu déroulant avec des options
        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var contextMenu = new ContextMenu();

            // Option Volume
            var volumeMenuItem = new MenuItem { Header = "Volume", Background = new SolidColorBrush(Colors.Gray), Foreground = Brushes.White };
            volumeMenuItem.Click += VolumeMenuItem_Click;
            contextMenu.Items.Add(volumeMenuItem);

            // Option Mode Plein Écran
            var fullscreenMenuItem = new MenuItem { Header = "Plein écran", Background = new SolidColorBrush(Colors.Gray), Foreground = Brushes.White };
            fullscreenMenuItem.Click += FullscreenMenuItem_Click;
            contextMenu.Items.Add(fullscreenMenuItem);

            // Personnalisation du ContextMenu
            contextMenu.Background = new SolidColorBrush(Colors.Black);
            contextMenu.Foreground = Brushes.White;
            contextMenu.PlacementTarget = sender as Button;
            contextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;

            contextMenu.IsOpen = true;
        }

        // Modifier le volume de la musique
        private void VolumeMenuItem_Click(object sender, RoutedEventArgs e)
        {
            var volumeSlider = new Slider
            {
                Minimum = 0,
                Maximum = 1,
                Value = mediaPlayer.Volume,
                Width = 150,
                Margin = new Thickness(10)
            };

            volumeSlider.ValueChanged += (s, args) =>
            {
                mediaPlayer.Volume = volumeSlider.Value;
            };

            // Crée un menu pour ajuster le volume
            var volumeMenu = new ContextMenu();
            var volumeItem = new MenuItem { Header = "Réglez le volume" };
            volumeMenu.Items.Add(volumeSlider);
            volumeMenu.IsOpen = true;
        }

        // Passer en plein écran ou sortir du mode plein écran
        private void FullscreenMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Normal || WindowState == WindowState.Maximized && WindowStyle == WindowStyle.SingleBorderWindow)
            {
                WindowState = WindowState.Maximized; // Passer en plein écran
                WindowStyle = WindowStyle.None;
            }
            else
            {
                WindowState = WindowState.Maximized; // Sortir du mode plein écran
                WindowStyle = WindowStyle.SingleBorderWindow;
            }
        }

        // OTHER -------------------------------------------------------------------------------------------------------
        // Close pop up card
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            ImagePopup.Visibility = Visibility.Collapsed;
        }
    }
    // Classe représentant une carte
    public class Card : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string ImagePath { get; private set; }
        public string Category { get; private set; } // Ajout de la catégorie

        private BitmapImage _imageSource;
        public BitmapImage ImageSource
        {
            get { return _imageSource; }
            set
            {
                _imageSource = value;
                OnPropertyChanged(nameof(ImageSource));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public Card(string name, string imagePath, string category)
        {
            Name = name;
            ImagePath = imagePath;
            Category = category; // Initialisation de la catégorie

            try
            {
                ImageSource = new BitmapImage(new Uri(ImagePath, UriKind.RelativeOrAbsolute));
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"Erreur de chargement de l'image : {ex.Message}\nPath: {ImagePath}");
            }
        }
    }
}
