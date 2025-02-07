using D_D_Parker.Model;
using System.Text.Json;
using System.Windows;
using System.IO;
using Microsoft.VisualBasic;

namespace D_D_Parker.Controller
{
    internal class Config
    {
        public void SaveGame(
            bool isMorkhanSelected,
            bool isElwickSelected,
            Dictionary<string, Dictionary<string, List<Card>>> cardCategories,
            List<Card> discardedCards,
            List<String> spellTokens,
            List<String> lifeTokens,
            List<String> trapTokens,
            Dictionary<string, string> characterCards,
            int level,
            bool isHiverEternelSelected,
            bool isForetInterditeSelected,
            string selectedMode)
        {
            // Définir le dossier de sauvegarde
            string saveDirectory = "Save";

            // Vérifier si le dossier existe, sinon le créer
            if (!Directory.Exists(saveDirectory))
            {
                Directory.CreateDirectory(saveDirectory);
            }

            // Demander un nom de sauvegarde
            string saveName = Interaction.InputBox("Entrez un nom pour la sauvegarde :", "Nouvelle sauvegarde", "MaSauvegarde");
            if (string.IsNullOrWhiteSpace(saveName))
            {
                MessageBox.Show("La sauvegarde a été annulée.", "Annulation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Générer le chemin du fichier de sauvegarde
            string saveFilePath = Path.Combine(saveDirectory, $"save_{saveName}.json");

            // Vérifier si une sauvegarde avec le même nom existe déjà
            if (File.Exists(saveFilePath))
            {
                MessageBoxResult result = MessageBox.Show(
                    $"Une sauvegarde avec ce nom existe déjà.\nVoulez-vous l'écraser ?",
                    "Confirmation",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.No)
                {
                    MessageBox.Show("Sauvegarde annulée.", "Annulation", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }

            // Création de l'objet de sauvegarde
            var saveData = new GameSaveData
            {
                IsMorkhanSelected = isMorkhanSelected,
                IsElwickSelected = isElwickSelected,

                IsHiverEternelSelected = isHiverEternelSelected,
                IsForetInterditeSelected = isForetInterditeSelected,

                SelectedMode = selectedMode,

                Level = level,

                CardCategories = cardCategories,
                DiscardedCards = discardedCards,
                CharacterCards = characterCards,

                SpellTokens = spellTokens,
                LifeTokens = lifeTokens,
                TrapTokens = trapTokens,

                SaveName = saveName,
                SaveDate = DateTime.Now
            };

            try
            {
                // Sérialisation et écriture dans le fichier
                string json = JsonSerializer.Serialize(saveData, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(saveFilePath, json);

                MessageBox.Show($"Partie sauvegardée sous : {saveFilePath}", "Sauvegarde", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors de la sauvegarde : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static bool LoadGame(string saveName,
            out bool isMorkhanSelected,
            out bool isElwickSelected,
            out Dictionary<string, Dictionary<string, List<Card>>> cardCategories,
            out List<Card> discardedCards,
            out List<string> spellTokens,
            out List<string> lifeTokens,
            out List<string> trapTokens,
            out Dictionary<string, string> characterCards,
            out int level,
            out bool isHiverEternelSelected,
            out bool isForetInterditeSelected,
            out string selectedMode)
        {
            // Initialiser les valeurs par défaut
            isMorkhanSelected = false;
            isElwickSelected = false;
            cardCategories = new Dictionary<string, Dictionary<string, List<Card>>>();
            discardedCards = new List<Card>();
            spellTokens = new List<string>();
            lifeTokens = new List<string>();
            trapTokens = new List<string>();
            characterCards = new Dictionary<string, string>();
            level = 1;
            selectedMode = "";
            isHiverEternelSelected = false;
            isForetInterditeSelected = false;

            string saveDirectory = "Save";
            string saveFilePath = Path.Combine(saveDirectory, $"save_{saveName}.json");

            if (!File.Exists(saveFilePath))
            {
                MessageBox.Show("Aucune sauvegarde trouvée avec ce nom.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            try
            {
                // Lecture et désérialisation du fichier JSON
                string json = File.ReadAllText(saveFilePath);
                GameSaveData saveData = JsonSerializer.Deserialize<GameSaveData>(json);

                if (saveData == null)
                {
                    MessageBox.Show("Erreur lors du chargement de la sauvegarde.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                // Affectation des valeurs aux variables de sortie
                isMorkhanSelected = saveData.IsMorkhanSelected;
                isElwickSelected = saveData.IsElwickSelected;
                isHiverEternelSelected = saveData.IsHiverEternelSelected;
                isForetInterditeSelected = saveData.IsForetInterditeSelected;
                level = saveData.Level;
                cardCategories = saveData.CardCategories;
                discardedCards = saveData.DiscardedCards;
                spellTokens = saveData.SpellTokens;
                lifeTokens = saveData.LifeTokens;
                trapTokens = saveData.TrapTokens;
                characterCards = saveData.CharacterCards;
                selectedMode = saveData.SelectedMode;

                MessageBox.Show($"Partie chargée avec succès depuis : {saveFilePath}", "Chargement réussi", MessageBoxButton.OK, MessageBoxImage.Information);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erreur lors du chargement : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }


    }
}
