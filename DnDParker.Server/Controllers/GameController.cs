using DnDParker.Server.Data;
using DnDParker.Shared.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DnDParker.Server.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GamesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public GamesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> CreateGame([FromBody] CreateGameRequest request)
        {
            var game = new Game
            {
                GameName = request.GameName ?? "Nouvelle partie",
                MaxPlayers = request.MaxPlayers,
                HostName = request.HostName
            };

            _context.Games.Add(game);
            await _context.SaveChangesAsync(); // 🔥 OBLIGATOIRE

            return Ok(new CreateGameResponse
            {
                GameId = game.GameId
            });
        }

        // Annulation côté serveur
        [HttpDelete("{gameId}")]
        public async Task<IActionResult> CancelGame(Guid gameId, [FromQuery] string? playerName = null)
        {
            var game = await _context.Games
                .FirstOrDefaultAsync(g => g.GameId == gameId);

            if (game == null)
                return NotFound();

            if (string.IsNullOrEmpty(playerName) || game.HostName == playerName)
            {
                // Cas hôte : supprimer toute la partie et tous les joueurs
                var players = _context.GamePlayers.Where(p => p.GameId == gameId);
                _context.GamePlayers.RemoveRange(players);
                _context.Games.Remove(game);
            }
            else
            {
                // Cas joueur : supprimer seulement ce joueur
                var player = await _context.GamePlayers
                    .FirstOrDefaultAsync(p => p.GameId == gameId && p.PlayerName == playerName);
                if (player != null)
                    _context.GamePlayers.Remove(player);
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet]
        public async Task<IActionResult> GetGames([FromQuery] string? status)
        {
            var query = _context.Games.AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(g => g.Status == status);
            }

            var games = await query
                .OrderByDescending(g => g.CreatedAt)
                .ToListAsync();

            return Ok(games);
        }

        [HttpGet("{gameId}")]
        public async Task<IActionResult> GetGameById(Guid gameId)
        {
            var game = await _context.Games
                .FirstOrDefaultAsync(g => g.GameId == gameId);

            if (game == null)
                return NotFound("Partie introuvable.");

            return Ok(game);
        }

        [HttpPost("join")]
        public async Task<IActionResult> JoinGame([FromBody] JoinGameRequest request)
        {
            var gameId = request.GameId;

            var game = await _context.Games
                .FirstOrDefaultAsync(g => g.GameId == gameId);

            if (game == null)
                return NotFound("Partie introuvable.");

            // Vérifier si le joueur existe déjà dans cette partie
            var exists = await _context.GamePlayers
                .AnyAsync(p => p.GameId == gameId && p.PlayerName == request.PlayerName);

            if (exists)
                return BadRequest("Ce joueur a déjà rejoint la partie.");

            // Ajouter le joueur
            var player = new GamePlayer
            {
                GameId = gameId,
                PlayerName = request.PlayerName,
                JoinedAt = DateTime.UtcNow
            };

            _context.GamePlayers.Add(player);
            await _context.SaveChangesAsync();

            return Ok(new { PlayerId = player.GamePlayerId });
        }

        [HttpGet("{gameId}/players")]
        public async Task<IActionResult> GetPlayers(Guid gameId)
        {
            var players = await _context.GamePlayers
                .Where(p => p.GameId == gameId)
                .OrderBy(p => p.JoinedAt)
                .Select(p => p.PlayerName)
                .ToListAsync();

            return Ok(players);
        }

        [HttpPost("{gameId}/start")]
        public async Task<IActionResult> StartGame(Guid gameId,[FromBody] GameConfig config)
        {
            var game = await _context.Games
                .Include(g => g.Config)
                .FirstOrDefaultAsync(g => g.GameId == gameId);

            if (game == null)
                return NotFound("Partie introuvable.");

            if (game.Status != "Waiting")
                return BadRequest("La partie a déjà commencé.");

            // 🔗 Lier la config à la partie
            config.GameId = gameId;

            _context.GameConfigs.Add(config);

            game.Status = "InProgress";

            await _context.SaveChangesAsync();

            return Ok(config);
        }

        [HttpGet("{gameId}/config")]
        public async Task<IActionResult> GetGameConfig(Guid gameId)
        {
            var config = await _context.GameConfigs
                .FirstOrDefaultAsync(c => c.GameId == gameId);

            if (config == null)
                return NotFound();

            return Ok(config);
        }
    }

    // Classes pour la requête
    public class CreateGameRequest
    {
        public string? GameName { get; set; }
        public int MaxPlayers { get; set; }
        public string HostName { get; set; } = "";
    }

    public class JoinGameRequest
    {
        public Guid GameId { get; set; }
        public string PlayerName { get; set; } = string.Empty;
    }
}
