using DnDParker.Core.Controller;
using DnDParker.Core.Model;
using DnDParker.Core.Services;
using DnDParker.Shared.Models;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;


namespace DnDParker.Core
{
    public partial class MainWindow : Window
    {
        private MediaPlayer mediaPlayer = new MediaPlayer();

        private Dictionary<string, Dictionary<string, List<Card>>> cardCategories = new Dictionary<string, Dictionary<string, List<Card>>>();
        private List<Card> discardedCards = new List<Card>();

        private string _saveToDelete;
        
        // Pour éviter plusieurs changements de vidéo
        private bool isMainBackgroundActive = false;

        private HttpClient _httpClient = new HttpClient();
        private List<Game> _availableGames = new List<Game>();
        private Guid _gameId;
        private CancellationTokenSource _waitingPlayersCts;
        private List<string> _connectedPlayers = new();
        private CancellationTokenSource? _waitingGameCts;
        private CancellationTokenSource? _waitingGameStatusCts;
        private bool _isHost;


        public MainWindow()
        {
            InitializeComponent();

            var rnd = new Random();
            int randomId = rnd.Next(1000, 9999);
            PlayerNameTextBox.Text = $"player{randomId}";

            _httpClient = new HttpClient
            {
                BaseAddress = new Uri("http://localhost:5141/")
            };

            this.SizeChanged += OnWindowSizeChanged;

            this.MouseDown += BackgroundVideo_MouseDown;

            WindowState = WindowState.Maximized;
            WindowStyle = WindowStyle.None;

            ConfirmationPopup.Visibility = Visibility.Collapsed;
            SettingNewGame.Visibility = Visibility.Collapsed;
            OptionPopup.Visibility = Visibility.Collapsed;
            LoadGamePopup.Visibility = Visibility.Collapsed;
            ConfirmDeletePopup.Visibility = Visibility.Collapsed;
            PlayerName.Visibility = Visibility.Collapsed;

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
                    fadeInStoryboard.Begin(JoinGame);
                    fadeInStoryboard.Begin(LoadGame);
                    fadeInStoryboard.Begin(Option);
                    fadeInStoryboard.Begin(Exit);

                    PlayerName.Visibility = Visibility.Visible;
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
            JoinGame.Height = buttonHeight;
            LoadGame.Height = buttonHeight;
            Option.Height = buttonHeight;
            Exit.Height = buttonHeight;

            NewGame.Width = buttonWidth;
            JoinGame.Width = buttonWidth;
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

        private async void ConfirmNewGame_Click(object sender, RoutedEventArgs e)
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

            // ---------------- API ----------------
            Game createRequest = new Game
            {
                GameName = "Ma Partie",
                MaxPlayers = 6,
                HostName = PlayerNameTextBox.Text
            };

            var response = await _httpClient.PostAsJsonAsync(
                "api/Games",
                createRequest
            );

            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show(
                    $"Erreur création partie : {response.StatusCode}",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            var result = await response.Content.ReadFromJsonAsync<CreateGameResponse>();

            if (result == null || result.GameId == Guid.Empty)
            {
                MessageBox.Show("GameId invalide reçu depuis l'API");
                return;
            }
            _gameId = result.GameId;

            var joinHostRequest = new JoinGameRequest
            {
                GameId = _gameId,
                PlayerName = PlayerNameTextBox.Text
            };

            var hostResponse = await _httpClient.PostAsJsonAsync("api/Games/join", joinHostRequest);
            if (!hostResponse.IsSuccessStatusCode)
            {
                MessageBox.Show("Impossible d'ajouter l'hôte à la partie.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            // --------------------------------------

            // Afficher le popup d'attente des joueurs
            WaitingPlayersPopup.Visibility = Visibility.Visible;
            mainButton.Visibility = Visibility.Collapsed;

            // Initialiser la liste des joueurs avec l'hôte
            ConnectedPlayersListBox.ItemsSource = new List<string> { PlayerNameTextBox.Text };
            PlayerCountText.Text = "1 joueur connecté";

            _isHost = true;

            StartListeningForPlayers();
        }

        private async void StartGameButton_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            // Stop l'écoute
            _waitingPlayersCts?.Cancel();

            WaitingPlayersPopup.Visibility = Visibility.Collapsed;

            var config = new GameConfig
            {
                GameMode = (GameModeComboBox.SelectedItem as ComboBoxItem)?.Content.ToString(),
                HiverEternel = HiverEternelCheckBox.IsChecked == true,
                ForetInterdite = ForetInterditeCheckBox.IsChecked == true,
                Morkhan = MorkhanCheckBox.IsChecked == true,
                Elwick = ElwickCheckBox.IsChecked == true,
                Level = 1
            };

            try
            {
                var response = await _httpClient.PostAsJsonAsync(
                    $"api/games/{_gameId}/start",
                    config
                );

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Impossible de démarrer la partie.");
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur serveur : {ex.Message}");
                return;
            }

            LaunchInGameFromConfig(isHost: true, config);

            mediaPlayer.Stop();
            BackgroundVideo.Stop();

            this.Close();
        }

        private void CancelNewGame_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            // Cacher la boîte de confirmation
            ConfirmationPopup.Visibility = Visibility.Collapsed;
            SettingNewGame.Visibility = Visibility.Visible;
        }

        private void UpdateConnectedPlayers(List<string> players)
        {
            ConnectedPlayersListBox.ItemsSource = players;
            PlayerCountText.Text = $"{players.Count} joueur(s) connecté(s)";
            StartGameButton.IsEnabled = players.Count >= 1; // Activer bouton si au moins 1 joueur rejoint
        }

        private void StartListeningForPlayers()
        {
            _waitingPlayersCts = new CancellationTokenSource();
            var token = _waitingPlayersCts.Token;

            Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        // Exemple API : GET /api/Games/{gameId}/players
                        var response = await _httpClient.GetFromJsonAsync<List<string>>(
                            $"api/Games/{_gameId}/players");

                        if (response != null)
                        {
                            _connectedPlayers = response;

                            // Mise à jour UI (obligatoire via Dispatcher)
                            Dispatcher.Invoke(() =>
                            {
                                ConnectedPlayersListBox.ItemsSource = null;
                                ConnectedPlayersListBox.ItemsSource = _connectedPlayers;

                                PlayerCountText.Text =
                                    $"{_connectedPlayers.Count} joueur(s) connecté(s)";

                                StartGameButton.IsEnabled = _connectedPlayers.Count > 1;
                            });
                        }
                    }
                    catch
                    {
                        // Ignore erreurs réseau temporaires
                    }

                    await Task.Delay(2000); // refresh toutes les 2 secondes
                }
            }, token);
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

        private void SaveListBox_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (SaveListBox.SelectedItem is GameSaveData saveData)
            {
                bool success = Config.LoadGame(saveData.SaveName,
                 out bool isMorkhan, //ok
                 out bool isElwick, //ok
                 out var cardCats, //ok
                 out var discards, //ok
                 out var spells, //ok
                 out var lives, //ok
                 out var traps, //ok
                 out var charCards, //ok
                 out int lvl, //ok
                 out bool hiver, //ok
                 out bool foret, //ok
                 out string selectedMode); //ok

                if (success)
                {
                    bool newGame = false;
                    bool isHost = false;

                    // Lancer la nouvelle partie
                    mediaPlayer.Stop();
                    BackgroundVideo.Stop();
                    var newGameWindow = new InGame(newGame, selectedMode, hiver, foret, isMorkhan, isElwick, lvl, cardCats, discards, lives, spells, charCards, traps, _gameId, isHost);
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


        // JOIN GAME ---------------------------------------------------------------------------------------------------
        private void OpenJoinGamePopup_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            JoinGamePopup.Visibility = Visibility.Visible;
            mainButton.Visibility = Visibility.Collapsed;

            // Charger la liste des parties depuis l'API
            _ = LoadAvailableGamesAsync();
        }

        private void CloseJoinGamePopup_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            JoinGamePopup.Visibility = Visibility.Collapsed;
            mainButton.Visibility = Visibility.Visible;
        }

        private async Task LoadAvailableGamesAsync()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<List<Game>>(
                    "api/games?status=Waiting"
                );

                if (response != null)
                {
                    _availableGames = response;
                    AvailableGamesListBox.ItemsSource = _availableGames;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Erreur lors du chargement des parties : {ex.Message}",
                    "Erreur",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private async void JoinSelectedGame_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is Game game)
            {
                try
                {
                    _isHost = false;

                    var joinRequest = new JoinGameRequest
                    {
                        GameId = game.GameId,
                        PlayerName = PlayerNameTextBox.Text
                    };

                    var response = await _httpClient.PostAsJsonAsync(
                        "api/games/join",
                        joinRequest);

                    response.EnsureSuccessStatusCode();

                    _gameId = game.GameId;
                    _isHost = false;

                    // 🔒 UI
                    JoinGamePopup.Visibility = Visibility.Collapsed;
                    mainButton.Visibility = Visibility.Collapsed;

                    // 🪟 Popup attente
                    WaitingPlayersPopup.Visibility = Visibility.Visible;
                    WaitingTitleText.Text = "En attente du lancement de la partie...";
                    StartGameButton.Visibility = Visibility.Collapsed; // 👈 joueur
                    CancelWaitingButton.Visibility = Visibility.Visible;

                    // 👥 Initialisation minimale
                    ConnectedPlayersListBox.ItemsSource = new List<string> { PlayerNameTextBox.Text };
                    PlayerCountText.Text = "En attente du host...";

                    // 🔄 Attente du démarrage
                    _waitingGameStatusCts = new CancellationTokenSource();
                    _ = WaitForGameStartAsync(_gameId, _waitingGameStatusCts.Token);

                    // 🔁 Lancer la mise à jour de la liste des joueurs
                    _waitingPlayersCts = new CancellationTokenSource();
                    var token = _waitingPlayersCts.Token;

                    Task.Run(async () =>
                    {
                        while (!token.IsCancellationRequested)
                        {
                            try
                            {
                                var players = await _httpClient.GetFromJsonAsync<List<string>>($"api/Games/{_gameId}/players", token);
                                if (players != null)
                                {
                                    _connectedPlayers = players;

                                    // Mise à jour UI
                                    Dispatcher.Invoke(() =>
                                    {
                                        ConnectedPlayersListBox.ItemsSource = null;
                                        ConnectedPlayersListBox.ItemsSource = _connectedPlayers;
                                        PlayerCountText.Text = $"{_connectedPlayers.Count} joueur(s) connecté(s)";
                                    });
                                }
                            }
                            catch
                            {
                                // Ignore les erreurs réseau temporaires
                            }

                            await Task.Delay(2000, token);
                        }
                    }, token);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Impossible de rejoindre la partie : {ex.Message}",
                        "Erreur",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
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


        //SHARED METHODS ---------------------------------------------------------------------------------------------------
        private async Task WaitForGameStartAsync(Guid gameId, CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var game = await _httpClient.GetFromJsonAsync<Game>(
                        $"api/games/{gameId}",
                        token);

                    if (game?.Status == "InProgress")
                    {
                        var config = await _httpClient
                            .GetFromJsonAsync<GameConfig>($"api/games/{gameId}/config");

                        Dispatcher.Invoke(() =>
                        {
                            LaunchInGameFromConfig(isHost: false, config);
                        });

                        return;
                    }
                    await Task.Delay(2000, token);
                }
            }
            catch (TaskCanceledException)
            {
                // normal
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"Erreur synchronisation partie : {ex.Message}");
                    WaitingPlayersPopup.Visibility = Visibility.Collapsed;
                    mainButton.Visibility = Visibility.Visible;
                });
            }
        }

        private void LaunchInGameFromConfig(bool isHost, GameConfig config)
        {
            _waitingPlayersCts?.Cancel();
            _waitingGameStatusCts?.Cancel();

            mediaPlayer.Stop();
            BackgroundVideo.Stop();

            var inGameWindow = new InGame(
                true,
                config.GameMode,
                config.HiverEternel,
                config.ForetInterdite,
                config.Morkhan,
                config.Elwick,
                config.Level,
                cardCategories,
                discardedCards,
                null, null, null, null,
                _gameId,
                isHost
            );

            inGameWindow.Show();
            Close();
        }

        private async void CancelWaitingButton_Click(object sender, RoutedEventArgs e)
        {
            PlayClickSound();

            // Stop l'écoute des joueurs
            _waitingPlayersCts?.Cancel();

            try
            {
                string playerNameParam = _isHost ? null : PlayerNameTextBox.Text;

                var url = $"api/Games/{_gameId}";
                if (!string.IsNullOrEmpty(playerNameParam))
                {
                    url += $"?playerName={Uri.EscapeDataString(playerNameParam)}";
                }

                await _httpClient.DeleteAsync(url);
            }
            catch
            {
                // Ignore si le serveur ne répond pas
            }

            // Réinitialisation UI
            WaitingPlayersPopup.Visibility = Visibility.Collapsed;
            mainButton.Visibility = Visibility.Visible;

            ConnectedPlayersListBox.ItemsSource = null;
            PlayerCountText.Text = "0 joueur(s) connecté(s)";
            StartGameButton.IsEnabled = false;
        }
    }
}
