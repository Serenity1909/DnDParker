using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using System.Text.Json;

namespace DnDParker.Shared.Models
{
    public class Game
    {
        public Guid GameId { get; set; } = Guid.NewGuid();
        public string GameName { get; set; } = "";
        public int MaxPlayers { get; set; }
        public string Status { get; set; } = "Waiting"; // Waiting, InProgress, Finished
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public string HostName { get; set; } = "";
        public GameConfig? Config { get; set; }
}


    public class CreateGameResponse
    {
        public Guid GameId { get; set; }
    }

    public class JoinGameRequest
    {
        public Guid GameId { get; set; }
        public string PlayerName { get; set; } = string.Empty;
    }


}
