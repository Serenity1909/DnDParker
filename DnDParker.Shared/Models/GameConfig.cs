using System;
using System.Collections.Generic;
using System.Text;

namespace DnDParker.Shared.Models
{
    public class GameConfig
    {
        public int GameConfigId { get; set; }
        public Guid GameId { get; set; }
        public string GameMode { get; set; }
        public bool HiverEternel { get; set; }
        public bool ForetInterdite { get; set; }
        public bool Morkhan { get; set; }
        public bool Elwick { get; set; }
        public int Level { get; set; }
    }
}
