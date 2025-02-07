using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

using D_D_Parker.Controller;
using D_D_Parker.Model;
using System.IO;
using System.Text.Json;

namespace D_D_Parker
{
    public partial class MainWindow : Window
    {
        private MediaPlayer mediaPlayer = new MediaPlayer();

        private Dictionary<string, Dictionary<string, List<Card>>> cardCategories = new Dictionary<string, Dictionary<string, List<Card>>>();
        private List<Card> discardedCards = new List<Card>();

        private string _saveToDelete;
        
        // Pour éviter plusieurs changements de vidéo
        private bool isMainBackgroundActive = false;

        public MainWindow()
        {
            InitializeComponent();

            this.SizeChanged += OnWindowSizeChanged;

            this.MouseDown += BackgroundVideo_MouseDown;

            WindowState = WindowState.Maximized;
            WindowStyle = WindowStyle.None;

            ConfirmationPopup.Visibility = Visibility.Collapsed;
            SettingNewGame.Visibility = Visibility.Collapsed;
            OptionPopup.Visibility = Visibility.Collapsed;
            LoadGamePopup.Visibility = Visibility.Collapsed;
            ConfirmDeletePopup.Visibility = Visibility.Collapsed;

            BackgroundVideo.Play();
        }

        private void BackgroundVideo_MouseDown(object sender, MouseButtonEventArgs e)
        {
            ActiverFonctionnalité();
        }

        private void ActiverFonctionnalité()
        {
            if (!isMainBackgroundActive)
            {
                isMainBackgroundActive = true;
                BackgroundVideo.Source = new Uri("Resources/Video/MainBackground.mp4", UriKind.Relative);
                BackgroundVideo.Play();

                // Lire un son à l'ouverture de la fenêtre
                mediaPlayer.Open(new Uri(@"Resources/Music/MainMusic.mp3", UriKind.Relative));
                mediaPlayer.Play();
                BackgroundVideo.Play();

                // Utilisation d'un DispatcherTimer pour ajouter un léger délai avant de commencer l'animation
                var timer = new System.Windows.Threading.DispatcherTimer();

                timer.Interval = TimeSpan.FromMilliseconds(1000);  // Petit délai de 1000ms
                timer.Tick += (s, args) =>
                {
                    timer.Stop();  // Arrêter le timer après le premier tick

                    // Récupérer le Storyboard pour l'image
                    var imageFadeInStoryboard = (Storyboard)this.Resources["ImageFadeInStoryboard"];

                    // Démarrer l'animation pour l'image
                    imageFadeInStoryboard.Begin(TitleImg);

                    // Récupérer le Storyboard
                    var fadeInStoryboard = (Storyboard)this.Resources["FadeInStoryboard"];

                    // Démarrer l'animation pour chaque bouton
                    fadeInStoryboard.Begin(NewGame);
                    fadeInStoryboard.Begin(LoadGame);
                    fadeInStoryboard.Begin(Option);
                    fadeInStoryboard.Begin(Exit);
                };
                timer.Start();  // Démarrer le timer
            }
        }

        private void BackgroundVideo_MediaEnded(object sender, EventArgs e)
        {
            ActiverFonctionnalité();
            // Redémarrer la vidéo lorsque celle-ci se termine
            BackgroundVideo.Position = TimeSpan.Zero;
            BackgroundVideo.Play();  // Relancer la lecture
        }

        private void OnWindowSizeChanged(object sender, SizeChangedEventArgs e)
        {
            double buttonHeight = this.ActualHeight * 0.08; // 8% de la hauteur de l'écran
            double buttonWidth = this.ActualWidth * 0.5;    // 50% de la largeur de l'écran

            NewGame.Height = buttonHeight;
            LoadGame.Height = buttonHeight;
            Option.Height = buttonHeight;
            Exit.Height = buttonHeight;

            NewGame.Width = buttonWidth;
            LoadGame.Width = buttonWidth;
            Option.Width = buttonWidth;
            Exit.Width = buttonWidth;

            double aspectRatio = 297.0 / 185.0; // Ratio largeur/hauteur
            double newWidth = e.NewSize.Width * 0.8; // 80% de la largeur de la fenêtre
            double newHeight = newWidth / aspectRatio; // Calcul de la hauteur en fonction du ratio

            if (newHeight > 400) // Limiter la hauteur à 185 pixels
            {
                newHeight = 400;
                newWidth = newHeight * aspectRatio; // Recalculer la largeur en fonction de la hauteur maximale
            }

            TitleImg.Width = newWidth;
            TitleImg.Height = newHeight;
        }

        private void PlayClickSound()
        {
            var mediaPlayerclic = new MediaPlayer();
            mediaPlayerclic.Open(new Uri(@"Resources/Music/clicButton.mp3", UriKind.Relative));
            mediaPlayerclic.Play();
        }

        private void GameModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ForetInterditeCheckBox == null || ElwickCheckBox == null ||
                HiverEternelCheckBox == null || MorkhanCheckBox == null)
            {
                return; // Sortir si les CheckBox ne sont pas encore chargées
            }

            if (GameModeComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string selectedText = selectedItem.Content.ToString();

                if (selectedText == "Forêt Interdite")
                {
                    ForetInterditeCheckBox.IsChecked = true;
                    ElwickCheckBox.IsChecked = true;
                    HiverEternelCheckBox.IsChecked = false;
                    MorkhanCheckBox.IsChecked = false;
                }
                else if (selectedText == "Hiver Éternel")
                {
                    HiverEternelCheckBox.IsChecked = true;
                    MorkhanCheckBox.IsChecked = true;
                    ForetInterditeCheckBox.IsChecked = false;
                    ElwickCheckBox.IsChecked = false;
                }
                else
                {
                    // Désélectionne tout si "Jeu de Base" est choisi
                    ForetInterditeCheckBox.IsChecked = false;
                    ElwickCheckBox.IsChecked = false;
                    HiverEternelCheckBox.IsChecked = false;
                    MorkhanCheckBox.IsChecked = false;
                }
            }
        }

        // NEW GAME ---------------------------------------------------------------------------------------------------
        private void NewGame_Click_1(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            // Afficher la boîte de confirmation
            SettingNewGame.Visibility = Visibility.Visible;
            mainButton.Visibility = Visibility.Collapsed;
        }

        // init settings new game
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            ConfirmationPopup.Visibility = Visibility.Visible;
            SettingNewGame.Visibility = Visibility.Collapsed;
        }

        // cancel settings new game
        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            SettingNewGame.Visibility = Visibility.Collapsed;
            mainButton.Visibility = Visibility.Visible;
        }

        private void ConfirmNewGame_Click(object sender, RoutedEventArgs e)
        {
            var mediaPlayerBeginGame = new MediaPlayer();
            mediaPlayerBeginGame.Open(new Uri(@"Resources/Music/beginGame.mp3", UriKind.Relative));
            mediaPlayerBeginGame.Play();
            // Fermer la boîte de confirmation
            ConfirmationPopup.Visibility = Visibility.Collapsed;

            // Récupérer la sélection du ComboBox
            string selectedGameMode = (GameModeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();


            // Récupérer l'état des CheckBox
            bool isMorkhanSelected = MorkhanCheckBox.IsChecked == true;
            bool isElwickSelected = ElwickCheckBox.IsChecked == true;
            bool isHiverEternelSelected = HiverEternelCheckBox.IsChecked == true;
            bool isForetInterditeSelected = ForetInterditeCheckBox.IsChecked == true;

            bool newGame = true;

            // Lancer la nouvelle partie
            mediaPlayer.Stop();
            BackgroundVideo.Stop();
            var newGameWindow = new InGame(newGame, selectedGameMode, isHiverEternelSelected, isForetInterditeSelected, isMorkhanSelected, isElwickSelected, 1, cardCategories, discardedCards);
            newGameWindow.Show();
            this.Close();
        }

        private void CancelNewGame_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            // Cacher la boîte de confirmation
            ConfirmationPopup.Visibility = Visibility.Collapsed;
            SettingNewGame.Visibility = Visibility.Visible;
        }

        // LOAD GAME ---------------------------------------------------------------------------------------------------
        private void LoadGame_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            LoadSaveGames();
            LoadGamePopup.Visibility = Visibility.Visible;
            mainButton.Visibility = Visibility.Collapsed;
        }

        private void LoadSaveGames()
        {
            string saveDirectory = "Save";

            // Vérifie si le dossier de sauvegarde existe
            if (!Directory.Exists(saveDirectory))
            {
                Directory.CreateDirectory(saveDirectory);
            }

            // Liste pour stocker les sauvegardes
            var saveList = new List<GameSaveData>();

            // Récupérer tous les fichiers de sauvegarde
            string[] saveFiles = Directory.GetFiles(saveDirectory, "save_*.json");

            foreach (string filePath in saveFiles)
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    var saveData = JsonSerializer.Deserialize<GameSaveData>(json);

                    if (saveData != null)
                    {
                        saveList.Add(saveData);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur lors de la lecture de {filePath} : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            // Liaison de la liste à la ListBox
            SaveListBox.ItemsSource = saveList;
        }

        // Double-click sur une sauvegarde pour charger
        private void SaveListBox_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SaveListBox.SelectedItem is GameSaveData saveData)
            {
                bool success = Config.LoadGame(saveData.SaveName,
                    //ok
                 out bool isMorkhan,
                 //ok
                 out bool isElwick,

                 out var cardCats,
                 out var discards,
                 out var spells,
                 out var lives,
                 out var traps,
                 out var charCards,
                 //ok
                 out int lvl,
                 //ok
                 out bool hiver,
                 //ok
                 out bool foret,
                 //ok
                 out string selectedMode);

                if (success)
                {
                    bool newGame = false;

                    // Lancer la nouvelle partie
                    mediaPlayer.Stop();
                    BackgroundVideo.Stop();
                    var newGameWindow = new InGame(newGame, selectedMode, hiver, foret, isMorkhan, isElwick, lvl, cardCats, discards);
                    newGameWindow.Show();
                    this.Close();
                }
            }
        }

        private void CloseLoadGamePopup_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            mainButton.Visibility = Visibility.Visible;
            LoadGamePopup.Visibility = Visibility.Collapsed;
        }
       
        private void ShowDeleteConfirmation(object sender, RoutedEventArgs e)
        {
            // Récupérer le bouton qui a été cliqué
            Button button = sender as Button;
            if (button != null)
            {
                // Trouver l'élément ListBoxItem parent
                var listItem = button.DataContext as GameSaveData; // Assurez-vous que le DataContext est une instance de SaveGameData
                if (listItem != null)
                {
                    // Stocker le nom de la sauvegarde à supprimer
                    _saveToDelete = listItem.SaveName;
                    // Afficher la fenêtre de confirmation de suppression
                    ConfirmDeletePopup.Visibility = Visibility.Visible;
                }
            }
        }

        private void ConfirmDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_saveToDelete))
            {
                string filePath = Path.Combine("Save", $"save_{_saveToDelete}.json");
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }

            ConfirmDeletePopup.Visibility = Visibility.Collapsed;
            LoadSaveGames(); // Rafraîchir la liste
        }

        private void CancelDelete_Click(object sender, RoutedEventArgs e)
        {
            ConfirmDeletePopup.Visibility = Visibility.Collapsed;
        }

        // OPTION ---------------------------------------------------------------------------------------------------
        private void Option_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            OptionPopup.Visibility = Visibility.Visible;
            mainButton.Visibility = Visibility.Collapsed;
        }

        private void CloseOptionPopup_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            OptionPopup.Visibility = Visibility.Collapsed;
            mainButton.Visibility = Visibility.Visible;
        }

        private void ApplyOptionPopup_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            ApplyChanges();
        }

        private void ApplyAndCloseOptionPopup_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            ApplyChanges();
            OptionPopup.Visibility = Visibility.Collapsed;
            mainButton.Visibility = Visibility.Visible;
        }

        private void ApplyChanges()
        {
            string selectedMode = (DisplayModeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();
            if (selectedMode == "Fenêtré")
            {
                this.WindowState = WindowState.Normal;
                this.WindowStyle = WindowStyle.SingleBorderWindow;
            }
            else if (selectedMode == "Plein écran")
            {
                this.WindowState = WindowState.Maximized;
                this.WindowStyle = WindowStyle.None;
            }
            else if (selectedMode == "Plein écran fenêtré")
            {
                this.WindowState = WindowState.Maximized;
                this.WindowStyle = WindowStyle.SingleBorderWindow;
            }
        }

        // EXIT BUTTON ---------------------------------------------------------------------------------------------------
        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
