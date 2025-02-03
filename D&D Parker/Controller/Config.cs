using D_D_Parker.Model;
using System.Text.Json;
using System.Windows;
using System.IO;
using Microsoft.VisualBasic;

namespace D_D_Parker.Controller
{
    internal class Config
    {
        public void SaveGame(bool isMorkhanSelected, bool isElwickSelected, Dictionary<string, Dictionary<string, List<Card>>> cardCategories, List<Card> discardedCards, List<String> spellTokens, List<String> lifeTokens, List<String> trapTokens, Dictionary<string, string> characterCards)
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

        public void LoadGame(bool isMorkhanSelected, bool isElwickSelected)
        {
            string saveFilePath = "savegame.json";
            if (File.Exists(saveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(saveFilePath);
                    var saveData = JsonSerializer.Deserialize<GameSaveData>(json);

                    // Recover data
                    isMorkhanSelected = saveData?.IsMorkhanSelected ?? false;
                    isElwickSelected = saveData?.IsElwickSelected ?? false;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Erreur lors du chargement de la sauvegarde : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
