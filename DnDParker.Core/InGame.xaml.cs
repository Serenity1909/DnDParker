using DnDParker.Core.Controller;
using DnDParker.Core.Model;
using DnDParker.Core.Services;
using DnDParker.Shared.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Numerics;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DnDParker.Core
{
    public partial class InGame : Window
    {
        public PasswordViewModel ViewModel { get; set; }
        public bool NewGame { get; private set; }
        public string SelectedGameMode { get; private set; }
        public bool IsHiverEternelSelected { get; private set; }
        public bool IsForetInterditeSelected { get; private set; }
        public bool IsMorkhanSelectedInGame { get; private set; }
        public bool IsElwickSelectedInGame { get; private set; }
        public int Level { get; private set; }
        public Dictionary<string, Dictionary<string, List<Card>>> CardCat { get; private set; }
        public List<Card> Discard { get; private set; }
        public Dictionary<string, string> CharacterCards { get; private set; }
        public List<String> LifeTokens { get; private set; }
        public List<String> SpellTokens { get; private set; }
        public List<String> TrapTokens { get; private set; }

        private CardController cardController = new CardController();

        private MediaPlayer mediaPlayer = new MediaPlayer();

        private Dictionary<string, Dictionary<string, List<Card>>> cardCategories = new Dictionary<string, Dictionary<string, List<Card>>>(); // Dictionary of available in-game cards
        private Dictionary<string, Dictionary<string, List<Card>>> GameAllCards = new Dictionary<string, Dictionary<string, List<Card>>>(); // Dictionary of all cards
        private List<Card> discardedCards = new List<Card>();

        private DateTime lastClickTime = DateTime.MinValue;
        private const int DoubleClickThreshold = 500;

        private List<String> trapTokens;

        private Point _mousePosition;
        private bool _isDragging = false;
        private Image _draggedImage = null;

        private string passwordMd = "";
        private Action pendingAction;

        private Window cardWindow;

        public ObservableCollection<Item> Items { get; set; } = new ObservableCollection<Item>();
        private HttpClient _httpClient = new HttpClient();
        private SignalRService _signalR;
        private Guid _gameId;

        public InGame(bool newGame,
            string selectedGameMode,
            bool isHiverEternelSelected,
            bool isForetInterditeSelected,
            bool isMorkhanSelected,
            bool isElwickSelected,
            int level,
            Dictionary<string, Dictionary<string, List<Card>>> cardCat,
            List<Card> discard,
            List<String> lifeTokensLoad,
            List<string> spellTokensLoad,
            Dictionary<string, string> characterCards,
            List<String> trapTokensLoad,
            Guid gameId,
            bool isHost)
        {
            InitializeComponent();

            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("http://localhost:5141/")
            };

            DataContext = this;
            _gameId = gameId;

            Loaded += async (_, __) =>
            {
                _signalR = new SignalRService(
                    $"http://localhost:5141/gamehub?gameId={_gameId}"
                );

                // ✅ HANDLER AVANT StartAsync
                _signalR.OnTokenMoved((player, tokenType, fromTag, toTag) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        Debug.WriteLine($"[CLIENT] TokenMoved reçu {fromTag} -> {toTag}");

                        var fromGrid = FindGridByTag(fromTag);
                        var toGrid = FindGridByTag(toTag);
                        if (fromGrid == null || toGrid == null)
                            return;

                        var draggedImage = fromGrid.Children.OfType<Image>().FirstOrDefault();
                        if (draggedImage?.Source == null)
                            return;

                        var targetImage = toGrid.Children.OfType<Image>().FirstOrDefault();
                        if (targetImage == null)
                        {
                            targetImage = new Image { Stretch = Stretch.UniformToFill };
                            toGrid.Children.Add(targetImage);
                        }

                        targetImage.Source = draggedImage.Source;
                        draggedImage.Source = null;

                        List<string> tokenList = tokenType switch
                        {
                            "Life" => LifeTokens,
                            "Spell" => SpellTokens,
                            "Trap" => TrapTokens,
                            _ => null
                        };

                        if (tokenList != null)
                        {
                            tokenList.Remove(fromTag);
                            tokenList.Add(toTag);
                        }
                    });
                });

                _signalR.OnCardMoved((cardType, imagePath, fromTag, toTag) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        Debug.WriteLine($"[CLIENT] CardMoved {fromTag} -> {toTag}");

                        var fromGrid = FindGridByTag(fromTag);
                        var toGrid = FindGridByTag(toTag);
                        if (fromGrid == null || toGrid == null)
                            return;

                        var fromImage = fromGrid.Children.OfType<Image>().FirstOrDefault();
                        if (fromImage?.Source == null)
                            return;

                        var targetImage = toGrid.Children.OfType<Image>().FirstOrDefault();
                        if (targetImage == null)
                        {
                            targetImage = new Image { Stretch = Stretch.Uniform };
                            toGrid.Children.Add(targetImage);
                        }

                        targetImage.Source = new BitmapImage(new Uri(imagePath, UriKind.RelativeOrAbsolute));
                        targetImage.Tag = cardType;

                        fromImage.Source = null;
                        fromImage.Tag = null;
                    });
                });


                // ✅ ENSUITE SEULEMENT
                await _signalR.StartAsync();
            };

            PasswordPopup.Visibility = isHost
                ? Visibility.Visible
                : Visibility.Collapsed;

            CheckPasswordPopup.Visibility = Visibility.Collapsed;
      
            // Charger les items initiaux
            LoadItemsAsync();

            NewGame = newGame;
            SelectedGameMode = selectedGameMode;
            IsHiverEternelSelected = isHiverEternelSelected;
            IsForetInterditeSelected = isForetInterditeSelected;
            IsMorkhanSelectedInGame = isMorkhanSelected;
            IsElwickSelectedInGame = isElwickSelected;
            CardCat = cardCat;
            Discard = discard;
            CharacterCards = characterCards;
            Level = level;
            LifeTokens = lifeTokensLoad;
            SpellTokens = spellTokensLoad;
            TrapTokens = trapTokensLoad;

            if (!newGame)
            {
                LoadTokens(LifeTokens, "Life");
                LoadTokens(SpellTokens, "Spell");
                LoadTokens(TrapTokens, "Trap");
                LoadCharacterCards();
            }

            (cardCategories, GameAllCards, discardedCards) = cardController.LoadAvailableCards(SelectedGameMode, IsHiverEternelSelected, IsForetInterditeSelected, NewGame, Level, discardedCards, CardCat, Discard); // Charger les cartes disponibles

            CheckPasswordPopup.Visibility = Visibility.Collapsed;

            // Initialiser l'état des cases à cocher dans MD Button en fonction des variables
            chkForetInterdite.IsChecked = IsForetInterditeSelected;
            chkHiverEternel.IsChecked = IsHiverEternelSelected;
            chkElwick.IsChecked = IsElwickSelectedInGame;
            chkMorkhan.IsChecked = IsMorkhanSelectedInGame;

            if (!IsMorkhanSelectedInGame)
            {
                CardMorkhan.Visibility = Visibility.Collapsed;
                BagpackMorkhan.Visibility = Visibility.Collapsed;
                PaperMorkhan.Visibility = Visibility.Collapsed;
            }
            if (!IsElwickSelectedInGame)
            {
                CardElwick.Visibility = Visibility.Collapsed;
                BagpackElwick.Visibility = Visibility.Collapsed;
                PaperElwick.Visibility = Visibility.Collapsed;
            }

            mediaPlayer.Open(new Uri(@"Resources/Music/InGameMusic.mp3", UriKind.Relative));
            //mediaPlayer.Play();
            Level = level;
        }

        private Grid? FindGridByTag(string tag)
        {
            return FindVisualChild<Grid>(this, g => g.Tag?.ToString() == tag);
        }

        private T? FindVisualChild<T>(DependencyObject parent, Func<T, bool> predicate)
        where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T typedChild && predicate(typedChild))
                    return typedChild;

                var result = FindVisualChild(child, predicate);
                if (result != null)
                    return result;
            }
            return null;
        }

        private async Task InitSignalRAsync(bool isHost)
        {
            _signalR = new SignalRService(
                 $"http://localhost:5141/gamehub?gameId={_gameId}"
             );

            await _signalR.StartAsync();
        }

        private async void LoadItemsAsync()
        {
            try
            {
                var items = await _httpClient.GetFromJsonAsync<List<Item>>("api/items");
                if (items != null)
                {
                    foreach (var item in items)
                        Items.Add(item);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors du chargement des items : {ex.Message}");
            }
        }

        // CARD GESTION ---------------------------------------------------------------------------------------
        // For each Border, use the generic method
        private void Border_RightClick_Weapon(object sender, MouseButtonEventArgs e)
        {
            ShowCheckPasswordPopup(() =>
            {
                var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter"};

                var levelCards = new List<string> { "1", "2", "3", "Special"};

                cardController.Border_RightClick(sender, e, cardTypesMenu, new List<string> { "Weapon"}, new  List<string> {"1","2", "3", "Special"},
                    cardCategories, GameAllCards);
            });
        }

        private void Border_RightClick_Spell(object sender, MouseButtonEventArgs e)
        {
            ShowCheckPasswordPopup(() =>
            {
                var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter"};

                var levelCards = new List<string> { "1", "2", "3", "Special"};

                cardController.Border_RightClick(sender, e, cardTypesMenu, new List<string> { "Spell" }, new List<string> { "1", "2", "3", "Special"},
                    cardCategories, GameAllCards);
            });
        }

        private void Border_RightClick_Artefact(object sender, MouseButtonEventArgs e)
        {
            ShowCheckPasswordPopup(() =>
            {
                var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter"};

                var levelCards = new List<string> { "1", "2", "3", "Special"};

                cardController.Border_RightClick(sender, e, cardTypesMenu, new List<string> { "Artefact"}, new List<string> { "1", "2", "3", "Special"},
                    cardCategories, GameAllCards);
            });
        }

        private void Border_RightClick_Bagpack(object sender, MouseButtonEventArgs e)
        {
            ShowCheckPasswordPopup(() =>
            {
                var cardTypes = new List<string> { "Weapon", "Spell", "Artefact", "Potion"};
                var cardTypesMenu = new List<string> { "Base", "Forbidden_forest", "Eternal_winter"};

                var levelCards = new List<string> { "1", "2", "3", "Special"};

                cardController.Border_RightClick(sender, e, cardTypesMenu, cardTypes, new List<string> { "1", "2", "3", "Special" }, cardCategories, GameAllCards);
            });
        }

        // Add new card (chest button)
        private void ShowRandomCard(object sender, RoutedEventArgs e)
        {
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

            // Creation of the popup window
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

            Image cardImage = new Image
            {
                Source = new BitmapImage(new Uri(randomCard.ImagePath)),
                Width = 300,
                Height = 200,
                Stretch = Stretch.Uniform,
                Margin = new Thickness(0, 60, 0, 0)
            };

            // Apply a 90° rotation to the window to the right
            RotateTransform rotateTransform = new RotateTransform(90);

            // Apply this rotation to the card image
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

        // Recover card from discard pile
        private void DiscardPile_Click(object sender, RoutedEventArgs e)
        {
            ShowCheckPasswordPopup(() =>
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
            });
        }

        private void RestoreDiscardedCards(object sender, RoutedEventArgs e)
        {
            foreach (var card in discardedCards)
            {
                // Vérifier si la catégorie existe, sinon l'initialiser
                if (!cardCategories.ContainsKey(card.Category))
                {
                    cardCategories[card.Category] = new Dictionary<string, List<Card>>();
                }

                // Vérifier si le niveau existe dans la catégorie, sinon l'initialiser
                if (!cardCategories[card.Category].ContainsKey(card.Level))
                {
                    cardCategories[card.Category][card.Level] = new List<Card>();
                }

                // Ajouter la carte seulement si elle n'est pas déjà présente
                if (!cardCategories[card.Category][card.Level].Any(c => c.Name == card.Name))
                {
                    cardCategories[card.Category][card.Level].Add(card);
                }
            }

            // Vider discardedCards après la restauration
            discardedCards.Clear();
        }

        private void ToggleExtension(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox checkBox)
            {
                string extension = checkBox.Name switch
                {
                    "chkForetInterdite" => "Forbidden_forest",
                    "chkHiverEternel" => "Eternal_winter",
                    _ => null
                };

                if (extension == null) return;

                if (checkBox.IsChecked == true)
                {
                    AddExtensionCards(extension);
                    // Mettre à jour les propriétés booléennes en fonction de l'extension sélectionnée
                    if (checkBox.Name == "chkHiverEternel")
                        IsHiverEternelSelected = true;
                    else if (checkBox.Name == "chkForetInterdite")
                        IsForetInterditeSelected = true;
                }
                else
                {
                    RemoveExtensionCards(extension);
                    // Mettre à jour les propriétés booléennes en fonction de l'extension sélectionnée
                    if (checkBox.Name == "chkHiverEternel")
                        IsHiverEternelSelected = false;
                    else if (checkBox.Name == "chkForetInterdite")
                        IsForetInterditeSelected = false;
                }
            }
        }

        private void AddExtensionCards(string extension)
        {
            string[] subCategories = { "Weapon", "Spell", "Artefact", "Potion" };
            string[] allLevels = { "1", "2", "3", "Special" };

            foreach (var subCategory in subCategories)
            {
                foreach (var level in allLevels) // Parcourt tous les niveaux, y compris "Special"
                {
                    string folderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Cards", extension, subCategory, level);

                    if (Directory.Exists(folderPath))
                    {
                        string[] imageFiles = Directory.GetFiles(folderPath, "*.png");
                        foreach (string file in imageFiles)
                        {
                            string fileName = Path.GetFileNameWithoutExtension(file);
                            Card card = new(fileName, file, subCategory, level);
                            if (level != "Special")
                            {
                                if(int.Parse(level) <= Level)
                                {
                                    // Ajouter la carte dans cardCategories (avec le niveau)
                                    if (!cardCategories.ContainsKey(extension))
                                    {
                                        cardCategories[extension] = new Dictionary<string, List<Card>>();
                                    }
                                    if (!cardCategories[extension].ContainsKey(subCategory))
                                    {
                                        cardCategories[extension][subCategory] = new List<Card>();
                                    }

                                    if (!cardCategories[extension][subCategory].Any(c => c.Name == card.Name))
                                    {
                                        cardCategories[extension][subCategory].Add(card);
                                    }

                                }
                            }
                            // Ajouter la carte dans GameAllCards (sans tenir compte du niveau actuel)
                            if (!GameAllCards.ContainsKey(extension))
                            {
                                GameAllCards[extension] = new Dictionary<string, List<Card>>();
                            }
                            if (!GameAllCards[extension].ContainsKey(subCategory))
                            {
                                GameAllCards[extension][subCategory] = new List<Card>();
                            }

                            // Ajouter toutes les cartes (y compris celles avec le niveau "Special")
                            if (!GameAllCards[extension][subCategory].Any(c => c.Name == card.Name))
                            {
                                GameAllCards[extension][subCategory].Add(card);
                            }
                        }
                    }
                }
            }
        }

        private void RemoveExtensionCards(string extension)
        {
            if (cardCategories.ContainsKey(extension))
            {
                cardCategories.Remove(extension);
            }
            if (GameAllCards.ContainsKey(extension))
            {
                GameAllCards.Remove(extension);
            }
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
                        data.SetData(typeof(Image), imageControl);

                        // 🔹 Catégorie métier
                        string cardCategory = imageControl.Tag as string ?? "Unknown"; // <-- valeur par défaut
                        data.SetData("CardCategory", cardCategory);

                        // 🔥 CHEMIN IMAGE (source de vérité)
                        string imagePath = "Unknown";

                        if (imageControl.Source is BitmapImage bmp && bmp.UriSource != null)
                        {
                            // cas simple, BitmapImage avec UriSource
                            imagePath = bmp.UriSource?.ToString();
                        }
                        else
                        {
                            imagePath = ImageExtensions.GetImagePath(imageControl) ?? "Unknown";
                        }

                        if (imageControl.Source is BitmapSource bitmapSource)
                        {
                            // convertir BitmapSource en BitmapImage pour récupérer UriSource
                            if (bitmapSource is BitmapFrame frame && frame.Decoder != null)
                            {
                                var uri = frame.Decoder;
                                if (uri != null)
                                    imagePath = uri.ToString();
                            }
                        }

                        // Stocker dans la propriété attachée
                        ImageExtensions.SetImagePath(imageControl, imagePath);

                        // Ajouter dans le DataObject
                        data.SetData("ImagePath", imagePath);
                       
                        // Valeur par défaut pour éviter null
                        if (string.IsNullOrEmpty(imagePath))
                        {
                            imagePath = "Unknown";
                        }

                        DragDrop.DoDragDrop(imageControl, data, DragDropEffects.Move);
                    }
                }
            }
        }

        public static class ImageExtensions
        {
            public static readonly DependencyProperty ImagePathProperty =
                DependencyProperty.RegisterAttached(
                    "ImagePath",
                    typeof(string),
                    typeof(ImageExtensions),
                    new PropertyMetadata(null));

            public static void SetImagePath(UIElement element, string value)
                => element.SetValue(ImagePathProperty, value);

            public static string GetImagePath(UIElement element)
                => (string)element.GetValue(ImagePathProperty);
        }

        private void Grid_DragOver(object sender, DragEventArgs e)
        {
            var targetGrid = sender as Grid;
            if (targetGrid == null) return;

            string targetCategory = targetGrid.Tag as string;
            string draggedCategory = e.Data.GetData(typeof(string)) as string;
            // Vérification pour éviter les null
            targetCategory = targetCategory != null ? new string(targetCategory.Where(char.IsLetter).ToArray()) : "";
            draggedCategory = draggedCategory != null ? new string(draggedCategory.Where(char.IsLetter).ToArray()) : "";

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

        private async void Grid_Drop(object sender, DragEventArgs e)
        {
            var draggedImageSource = e.Data.GetData(typeof(BitmapImage)) as BitmapImage;
            var draggedImage = e.Data.GetData(typeof(Image)) as Image;
            var draggedCategory = e.Data.GetData("CardCategory") as string;
            var imagePath = e.Data.GetData("ImagePath") as string;
            var targetGrid = sender as Grid;

            if (draggedImageSource == null || draggedImage == null || targetGrid == null)
                return;

            var sourceGrid = VisualTreeHelper.GetParent(draggedImage) as Grid;
            if (sourceGrid == null)
                return;

            string fromTag = sourceGrid.Tag as string;
            string toTag = targetGrid.Tag as string;

            if (string.IsNullOrEmpty(fromTag) || string.IsNullOrEmpty(toTag))
                return;

            // =========================
            // 🧠 VALIDATION MÉTIER
            // =========================

            string targetCategory = new string(toTag.Where(char.IsLetter).ToArray());
            string cleanDraggedCategory = draggedCategory != null
                ? new string(draggedCategory.Where(char.IsLetter).ToArray())
                : "";

            if (!targetCategory.StartsWith("Bagpack") &&
                !targetCategory.StartsWith(cleanDraggedCategory))
                return;

            var targetImage = targetGrid.Children.OfType<Image>().FirstOrDefault();
            if (targetImage == null)
            {
                targetImage = new Image { Stretch = Stretch.UniformToFill };
                targetGrid.Children.Add(targetImage);
            }

            bool isSwap = targetImage.Source != null;

            // ❌ interdit défausse → slot occupé
            if (isSwap && draggedImage.Tag as string == "DiscardPile")
                return;

            // =========================
            // 🖼️ APPLICATION VISUELLE
            // =========================

            if (!isSwap)
            {
                // MOVE SIMPLE
                targetImage.Source = draggedImageSource;

                draggedImage.Source = null;
            }
            else
            {
                // SWAP
                var tempSource = targetImage.Source;

                targetImage.Source = draggedImageSource;

                draggedImage.Source = tempSource;
            }

            // =========================
            // 🌐 SYNC SERVEUR
            // =========================

            if (!string.IsNullOrEmpty(imagePath))
            {
                await _signalR.SendCardMove(
                    _gameId,
                    cleanDraggedCategory,
                    imagePath,
                    fromTag,
                    toTag
                );
            }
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

        private async void Grid_Drop_Token(object sender, DragEventArgs e)
        {
            var draggedImage = e.Data.GetData(typeof(Image)) as Image;
            var targetGrid = sender as Grid;

            if (draggedImage == null || targetGrid == null)
                return;

            var draggedGrid = VisualTreeHelper.GetParent(draggedImage) as Grid;
            if (draggedGrid == null)
                return;

            // Vérifier que les tags des grilles correspondent sur les 9 premiers caractères
            if (targetGrid.Children.OfType<Image>().FirstOrDefault()?.Source != null ||
                draggedGrid.Tag.ToString().Substring(0, 9) != targetGrid.Tag.ToString().Substring(0, 9))
                return;

            // --- Déplacer visuellement ---
            var targetImage = targetGrid.Children.OfType<Image>().FirstOrDefault();
            if (targetImage == null)
            {
                targetImage = new Image { Stretch = Stretch.UniformToFill };
                targetGrid.Children.Add(targetImage);
            }

            targetImage.Source = draggedImage.Source;
            draggedImage.Source = null;

            // --- Mettre à jour l'état interne ---
            string tagDragged = draggedGrid.Tag.ToString();
            string tagTarget = targetGrid.Tag.ToString();

            // Type de token : Life / Spell / Trap
            string tokenType = tagDragged.Split('_')[0];

            List<string> tokenList = tokenType switch
            {
                "Life" => LifeTokens,
                "Spell" => SpellTokens,
                "Trap" => TrapTokens,
                _ => null
            };

            if (tokenList != null)
            {
                // Retirer l'ancien tag et ajouter le nouveau
                tokenList.Remove(tagDragged);
                tokenList.Add(tagTarget);
            }

            // --- Identifier le joueur ---
            string player = tagDragged.Substring(tokenType.Length, tagDragged.IndexOf('_') - tokenType.Length);

            // --- Envoyer le mouvement via SignalR ---
            await _signalR.SendTokenMove(_gameId, player, tokenType, tagDragged, tagTarget);
        }

        private void Grid_DragOver_Token(object sender, DragEventArgs e)
        {
            // On permet simplement de déplacer l'image sans conditions supplémentaires
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        // SETTING ----------------------------------------------------------------------------------------------------
        private void SaveGameMenuItem_Click(object sender, RoutedEventArgs e)
        {
            // Récupérer les jetons pour Mialye et Jozan pour les sorts et les vies
            var spellTokensMialye = TokenController.GetTokensFromGrids(CanvasMialye, "SpellMialye_");
            var spellTokensJozan = TokenController.GetTokensFromGrids(CanvasJozan, "SpellJozan_");
            var spellTokensElwick = TokenController.GetTokensFromGrids(CanvasElwick, "SpellElwick_");

            var lifeTokensMialye = TokenController.GetTokensFromGrids(CanvasMialye, "LifeMialye_");
            var lifeTokensJozan = TokenController.GetTokensFromGrids(CanvasJozan, "LifeJozan_");
            var lifeTokensMorkhan = TokenController.GetTokensFromGrids(CanvasMorkhan, "LifeMorkahn_");
            var lifeTokensRegdar = TokenController.GetTokensFromGrids(CanvasRegdar, "LifeRegdar_");
            var lifeTokensLidda = TokenController.GetTokensFromGrids(CanvasLidda, "LifeLidda_");
            var lifeTokensElwick = TokenController.GetTokensFromGrids(CanvasElwick, "LifeElwick_");

            var trapTokensLidda = TokenController.GetTokensFromGrids(CanvasLidda, "TrapLidda_");

            // Combiner les jetons de Mialye et Jozan pour les sorts et les vies
            SpellTokens = spellTokensMialye
                .Concat(spellTokensJozan)
                .Concat(spellTokensElwick)
                .ToList();

            LifeTokens = lifeTokensMialye
                .Concat(lifeTokensJozan)
                .Concat(lifeTokensMorkhan)
                .Concat(lifeTokensRegdar)
                .Concat(lifeTokensLidda)
                .Concat(lifeTokensElwick)   
                .ToList();
            trapTokens = trapTokensLidda;

            var characterCards = new Dictionary<string, string>();

            // Récupérer les images des cartes des personnages
            var characters = new List<(string, Grid, Grid)>
            {
                ("Mialye", CardMialye, BagpackMialye),
                ("Jozan", CardJozan, BagpackJozan),
                ("Regdar", CardRegdar, BagpackRegdar),
                ("Lidda", CardLidda, BagpackLidda),
                ("Elwick", CardElwick, BagpackElwick),
                ("Morkhan", CardMorkhan, BagpackMorkhan)
            };

            foreach (var (name, cardGrid, bagpackGrid) in characters)
            {
                foreach (var grid in new List<Grid> { cardGrid, bagpackGrid })
                {
                    foreach (var child in grid.Children)
                    {
                        if (child is Grid subGrid)
                        {
                            foreach (var subChild in subGrid.Children)
                            {
                                if (subChild is Image img && !string.IsNullOrEmpty(img.Source?.ToString()))
                                {
                                    characterCards[img.Name] = img.Source.ToString();
                                }
                            }
                        }
                    }
                }
            }

            var saveGame = new Config();
           saveGame.SaveGame(
               IsMorkhanSelectedInGame,
               IsElwickSelectedInGame,
               cardCategories, discardedCards,
               SpellTokens, LifeTokens,
               trapTokens,
               characterCards,
               Level,
               IsHiverEternelSelected,
               IsForetInterditeSelected,
               SelectedGameMode);
        }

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

        private void MainWindow_Click(object sender, RoutedEventArgs e)
        {
            mediaPlayer.Stop();

            var mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }

        private void ExitGame_Click(object sender, RoutedEventArgs e)
        {
            mediaPlayer.Stop();
            this.Close();
        }

        // MD SETTING ----------------------------------------------------------------------------------------------------
        private void MdChooseLevel(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem menuItem)
            {
                string header = menuItem.Header.ToString(); // Récupère le texte du MenuItem
                if (int.TryParse(header.Replace("Level ", ""), out int level))
                {
                    Level = level;
                    NewGame = false;
                    (cardCategories, GameAllCards, discardedCards) = cardController.LoadAvailableCards(
                        SelectedGameMode, IsHiverEternelSelected, IsForetInterditeSelected, NewGame, Level, discardedCards, CardCat, Discard);
                }
            }
        }

        private void ValidatePassword(object sender, RoutedEventArgs e)
        {
            // ✅ 1. Lire IMMEDIATEMENT
            string password = PasswordBox?.Password;
            string confirm = ConfirmPasswordBox?.Password;

            // 🔒 Sécurité null
            if (PasswordBox == null || ConfirmPasswordBox == null)
                return;

            if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(confirm))
            {
                MessageBox.Show(
                    "Les champs ne peuvent pas être vides.",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (password != confirm)
            {
                MessageBox.Show(
                    "Les mots de passe ne correspondent pas.",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // ✅ 2. Stockage
            passwordMd = password;

            // ✅ 3. Nettoyage AVANT disparition
            PasswordBox.Clear();
            ConfirmPasswordBox.Clear();

            // ✅ 4. ENSUITE seulement on cache
            PasswordPopup.Visibility = Visibility.Collapsed;
        }

        private void CheckPassword(object sender, RoutedEventArgs e)
        {
            if (CheckPasswordBox == null)
                return;

            var entered = CheckPasswordBox.Password;

            if (entered == passwordMd)
            {
                CheckPasswordBox.Clear();
                CheckPasswordPopup.Visibility = Visibility.Collapsed;
                pendingAction?.Invoke();
            }
            else
            {
                MessageBox.Show(
                    "Mot de passe incorrect.",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void PasswordBox_Loaded(object sender, RoutedEventArgs e)
        {
            var pb = sender as PasswordBox;
            pb.Clear();
        }

        private void ConfirmPasswordBox_Loaded(object sender, RoutedEventArgs e)
        {
            var pb = sender as PasswordBox;
            pb.Clear();
        }

        private void ShowCheckPasswordPopup(Action actionOnSuccess)
        {
            Dispatcher.Invoke(() =>
            {
                pendingAction = actionOnSuccess;
                CheckPasswordPopup.Visibility = Visibility.Visible;
            });
        }

        private void ExitCheckPassword_Click(object sender, RoutedEventArgs e)
        {
            CheckPasswordPopup.Visibility = Visibility.Collapsed;
            CheckPasswordBox.Password = ""; // Reset le champ
            pendingAction = null;
        }

        private void ToggleCharacter(object sender, RoutedEventArgs e)
        {
            // Vérifier l'état des cases à cocher et ajuster la visibilité
            if (chkElwick.IsChecked == true)
            {
                CardElwick.Visibility = Visibility.Visible;
                BagpackElwick.Visibility = Visibility.Visible;
                PaperElwick.Visibility = Visibility.Visible;
            }
            else
            {
                CardElwick.Visibility = Visibility.Collapsed;
                BagpackElwick.Visibility = Visibility.Collapsed;
                PaperElwick.Visibility = Visibility.Collapsed;
            }

            if (chkMorkhan.IsChecked == true)
            {
                CardMorkhan.Visibility = Visibility.Visible;
                BagpackMorkhan.Visibility = Visibility.Visible;
                PaperMorkhan.Visibility = Visibility.Visible;
            }
            else
            {
                CardMorkhan.Visibility = Visibility.Collapsed;
                BagpackMorkhan.Visibility = Visibility.Collapsed;
                PaperMorkhan.Visibility = Visibility.Collapsed;
            }
        }

        // LOAD GAME ----------------------------------------------------------------------------------------------------
        public void LoadTokens(List<string> tokens, string tokenType)
        {
            // Liste des Canvas contenant les jetons
            var canvases = new List<Canvas> { CanvasMialye, CanvasJozan, CanvasMorkhan, CanvasRegdar, CanvasLidda, CanvasElwick };

            // Supprimer toutes les images des Grid correspondant au type de jeton (Life ou Spell)
            foreach (var canvas in canvases)
            {
                foreach (var child in canvas.Children)
                {
                    if (child is Grid grid && grid.Tag is string tag && tag.StartsWith(tokenType))
                    {
                        // Trouver toutes les images dans le Grid et réinitialiser leur source
                        foreach (var image in grid.Children.OfType<Image>())
                        {
                            image.Source = null; // Supprime la source de l'image sans supprimer l'image elle-même
                        }
                    }
                }
            }

            // Ajouter les jetons selon la sauvegarde
            foreach (string tokenTag in tokens)
            {
                // Chercher dans tous les Canvas le Grid correspondant
                Grid grid = null;
                foreach (var canvas in canvases)
                {
                    grid = canvas.Children.OfType<Grid>().FirstOrDefault(g => g.Tag as string == tokenTag);
                    if (grid != null) break; // Dès qu'on trouve, on arrête la recherche
                }

                if (grid != null)
                {
                    // Vérifier si le jeton appartient à Morkhan ou Elwick pour ajuster la taille
                    bool isBigToken = tokenTag.Contains("Morkahn") || tokenTag.Contains("Elwick");
                    string imageSource = tokenType == "Trap"
                        ? "Resources/Img/piege_off.png"
                        : "Resources/Img/token_Sans_fond.png";

                    Image tokenImage = new Image
                    {
                        Source = new BitmapImage(new Uri(imageSource, UriKind.Relative)),
                        Width = isBigToken ? 70 : 9,
                        Height = isBigToken ? 70 : 9
                    };

                    // Ajouter l'événement pour le drag & drop
                    tokenImage.PreviewMouseLeftButtonDown += Image_PreviewMouseLeftButtonDown;

                    grid.Children.Add(tokenImage); // Ajouter l'image du jeton
                }
            }
        }
        public void LoadCharacterCards()
        {
            if (CharacterCards == null || CharacterCards.Count == 0)
                return;

            var characters = new List<(string, Grid, Grid)>
            {
                ("Mialye", CardMialye, BagpackMialye),
                ("Jozan", CardJozan, BagpackJozan),
                ("Regdar", CardRegdar, BagpackRegdar),
                ("Lidda", CardLidda, BagpackLidda),
                ("Elwick", CardElwick, BagpackElwick),
                ("Morkhan", CardMorkhan, BagpackMorkhan)
            };

            foreach (var (name, cardGrid, bagpackGrid) in characters)
            {
                foreach (var grid in new List<Grid> { cardGrid, bagpackGrid })
                {
                    foreach (var child in grid.Children)
                    {
                        if (child is Grid subGrid)
                        {
                            foreach (var subChild in subGrid.Children)
                            {
                                if (subChild is Image img && CharacterCards.ContainsKey(img.Name))
                                {
                                    img.Source = new BitmapImage(new Uri(CharacterCards[img.Name], UriKind.RelativeOrAbsolute));
                                    if (bagpackGrid.Children.Contains(subGrid))
                                    {
                                        var imagePath = CharacterCards[img.Name]; // Le chemin complet de l'image

                                        // Assurez-vous que le chemin contient "Resources\Cards"
                                        if (imagePath.Contains("Resources/Cards"))
                                        {
                                            // Extraire la portion du chemin après "Resources\Cards"
                                            var basePath = "Resources/Cards/";
                                            var relativePath = imagePath.Substring(imagePath.IndexOf(basePath) + basePath.Length);

                                            // Séparer le chemin par les antislashs et récupérer le deuxième dernier élément
                                            var pathParts = relativePath.Split('/');
                                            var category = pathParts.Length >= 2 ? pathParts[pathParts.Length - 3] : "";

                                            // Définir le Tag avec le mot extrait (la catégorie)
                                            img.Tag = category;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        // OTHER -------------------------------------------------------------------------------------------------------
        // Close pop up card
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            ImagePopup.Visibility = Visibility.Collapsed;
        }

        private void Button_LeftClick(object sender, RoutedEventArgs e)
        {
            Button btn = sender as Button;
            if (btn?.Name == "ButtonMD" && btn?.ContextMenu != null)
            {
                ShowCheckPasswordPopup(() =>
                {
                    // Une fois que la vérification est terminée, ouvrir le ContextMenu
                    btn.ContextMenu.PlacementTarget = btn;
                    btn.ContextMenu.IsOpen = true;
                });
            }
            else
            {
                btn.ContextMenu.PlacementTarget = btn;
                btn.ContextMenu.IsOpen = true;
            }
        }
    }
}
