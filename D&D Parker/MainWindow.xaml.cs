using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace D_D_Parker
{
    public partial class MainWindow : Window
    {
        private MediaPlayer mediaPlayer = new MediaPlayer();

        public MainWindow()
        {
            InitializeComponent();

            this.SizeChanged += OnWindowSizeChanged;

            // Lire un son à l'ouverture de la fenêtre
            mediaPlayer.Open(new Uri(@"Resources/Music/MainMusic.mp3", UriKind.Relative));
            mediaPlayer.Play();
            BackgroundVideo.Play();

            ConfirmationPopup.Visibility = Visibility.Collapsed;
            SettingNewGame.Visibility = Visibility.Collapsed;
        }

        // Cette méthode est appelée au chargement de la fenêtre
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Utilisation d'un DispatcherTimer pour ajouter un léger délai avant de commencer l'animation
            var timer = new System.Windows.Threading.DispatcherTimer();

            timer.Interval = TimeSpan.FromMilliseconds(2000);  // Petit délai de 1000ms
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

        private void BackgroundVideo_MediaEnded(object sender, EventArgs e)
        {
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

        // EXIT BUTTON
        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void NewGame_Click_1(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
            // Afficher la boîte de confirmation
            SettingNewGame.Visibility = Visibility.Visible;
            mainButton.Visibility = Visibility.Collapsed;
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
            var newGameWindow = new InGame(newGame, selectedGameMode, isHiverEternelSelected, isForetInterditeSelected, isMorkhanSelected, isElwickSelected);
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

        private void LoadGame_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
        }

        private void Option_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();
        }

        // init settings new game
        private void Button_Click(object sender, RoutedEventArgs e)
        {
            ConfirmationPopup.Visibility = Visibility.Visible;
            SettingNewGame.Visibility = Visibility.Collapsed;
        }

        // cancel settings new game
        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            SettingNewGame.Visibility = Visibility.Collapsed;
            mainButton.Visibility = Visibility.Visible;
        }
    }
}
