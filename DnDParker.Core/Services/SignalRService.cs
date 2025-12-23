using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace DnDParker.Core.Services
{
    public class SignalRService
    {
        private readonly HubConnection _connection;

        public SignalRService(string hubUrl)
        {
            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect()
                .Build();
        }

        public async Task StartAsync()
        {
            if (_connection.State == HubConnectionState.Disconnected)
                await _connection.StartAsync();
        }

        // ---------- MD PASSWORD ----------

        public Task SetMdPasswordAsync(Guid gameId, string password)
        {
            return _connection.InvokeAsync("SetMdPassword", gameId, password);
        }

        public Task<string?> GetMdPasswordAsync(Guid gameId)
        {
            return _connection.InvokeAsync<string?>("GetMdPassword", gameId);
        }

        // ---------- EVENTS ----------

        public void On(string methodName, Action handler)
        {
            _connection.On(methodName, handler);
        }

        // ---------- TOKEN MOVEMENT ----------

        // Envoyer le déplacement d’un token
        public Task SendTokenMove(Guid gameId, string player, string tokenType, string fromTag, string toTag)
        {
            return _connection.InvokeAsync("TokenMoved", gameId, player, tokenType, fromTag, toTag);
        }

        // Recevoir un déplacement de token depuis le serveur
        public void OnTokenMoved(Action<string, string, string, string> handler)
        {
            _connection.On("TokenMoved", (string player, string tokenType, string fromTag, string toTag) =>
            {
                handler(player, tokenType, fromTag, toTag);
            });
        }
    }
}
