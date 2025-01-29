using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace D_D_Parker.Model
{
    internal class GameSaveData
    {
        public bool IsMorkhanSelected { get; set; }
        public bool IsElwickSelected { get; set; }

        //public Dictionary<string, Dictionary<string, List<Card>>> CardCategories { get; set; } = new();
        //public List<Card> DiscardedCards { get; set; } = new();

        // Sauvegarde des cartes de Mialye
        public string MialyeWeaponImage { get; set; } = "";
        public string MialyeArtefactImage { get; set; } = "";
        public string MialyeSpellImage { get; set; } = "";
    }
}
