using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DnDParker.Core.Model
{
    internal class GameSaveData
    {
        public bool IsMorkhanSelected { get; set; }
        public bool IsElwickSelected { get; set; }
        public bool IsHiverEternelSelected { get; set; }
        public bool IsForetInterditeSelected { get; set; }
        public string SelectedMode { get; set; }
        public int Level { get; set; }

        // Ajout des cartes disponibles et des discardCards
        public Dictionary<string, Dictionary<string, List<Card>>> CardCategories { get; set; } = new();
        public List<Card> DiscardedCards { get; set; } = new();
        // Ajout des cartes des personnages
        public Dictionary<string, string> CharacterCards { get; set; } = new();

        public List<String> SpellTokens { get; set; }
        public List<String> LifeTokens { get; set; }
        public List<String> TrapTokens { get; set; }

        public string SaveName { get; set; }
        public DateTime SaveDate { get; set; }
    }
}
