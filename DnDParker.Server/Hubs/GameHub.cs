using DnDParker.Shared.Models;
using Microsoft.AspNetCore.SignalR;

namespace DnDParker.Server.Hubs;

public class GameHub : Hub
{
    // Quand un joueur rejoint une partie
    public async Task JoinGame(string gameId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, gameId);
    }

    // Quand un joueur quitte une partie
    public async Task LeaveGame(string gameId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, gameId);
    }

    // Exemples : ajouter / mettre à jour / supprimer un item pour une partie
    public async Task AddItem(string gameId, Item item)
    {
        await Clients.Group(gameId).SendAsync("ItemAdded", item);
    }

    public async Task UpdateItem(string gameId, Item item)
    {
        await Clients.Group(gameId).SendAsync("ItemUpdated", item);
    }

    public async Task DeleteItem(string gameId, int itemId)
    {
        await Clients.Group(gameId).SendAsync("ItemDeleted", itemId);
    }
}
