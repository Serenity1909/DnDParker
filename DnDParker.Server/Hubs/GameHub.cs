using DnDParker.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using System.Diagnostics;


namespace DnDParker.Server.Hubs;

public class GameHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var gameId = Context.GetHttpContext()?.Request.Query["gameId"];
        Debug.WriteLine($"Connected {Context.ConnectionId} gameId={gameId}");

    if (Guid.TryParse(gameId, out var gid))
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, gid.ToString());
        Debug.WriteLine($"Ajouté au groupe {gid}");
    }
    else
    {
            Debug.WriteLine("⚠️ gameId invalide ou absent");
    }

    await base.OnConnectedAsync();
    }

    public async Task TokenMoved(Guid gameId, string player, string tokenType, string fromTag, string toTag)
    {
        Debug.WriteLine($"TokenMoved reçu | gameId={gameId} | {fromTag} -> {toTag}");

        // Envoyer le mouvement à tous les autres joueurs du même groupe
        await Clients.OthersInGroup(gameId.ToString())
            .SendAsync("TokenMoved", player, tokenType, fromTag, toTag);
    }

    public async Task CardMoved(Guid gameId, string cardType, string cardImagePath, string fromTag, string toTag)
    {
        Debug.WriteLine($"CardMoved | {fromTag} -> {toTag}");

        await Clients.OthersInGroup(gameId.ToString())
            .SendAsync(
                "CardMoved", cardType, cardImagePath, fromTag, toTag);
    }
}
