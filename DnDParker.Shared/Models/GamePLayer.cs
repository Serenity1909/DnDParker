using System;
using System.Collections.Generic;
using System.Text;

namespace DnDParker.Shared.Models
{
        public class GamePlayer
        {
            public int GamePlayerId { get; set; }
            public Guid GameId { get; set; }
            public string PlayerName { get; set; } = "";
            public DateTime JoinedAt { get; set; } = DateTime.Now;
        }
}
