using Microsoft.EntityFrameworkCore;
using DnDParker.Shared.Models;

namespace DnDParker.Server.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Game> Games => Set<Game>();
    public DbSet<GamePlayer> GamePlayers { get; set; }
    public DbSet<GameConfig> GameConfigs { get; set; }
    public DbSet<Item> Items => Set<Item>();
}
