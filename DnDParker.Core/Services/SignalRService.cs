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

        #region *** TOKEN ***
        // ---------- TOKEN MOVEMENT ----------

        public Task SendTokenMove(Guid gameId, string player, string tokenType, string fromTag, string toTag)
        {
            return _connection.InvokeAsync("TokenMoved", gameId, player, tokenType, fromTag, toTag);
        }

        // ---------- TOKEN EVENTS ----------

        public void OnTokenMoved(Action<string, string, string, string> handler)
        {
            _connection.On("TokenMoved", (string player, string tokenType, string fromTag, string toTag) =>
            {
                handler(player, tokenType, fromTag, toTag);
            });
        }
        #endregion

        #region *** CARD ***
        // ---------- CARD MOVEMENT ----------

        public Task SendCardMove(Guid gameId, string cardType, string cardImagePath, string fromTag, string toTag)
        {
            return _connection.InvokeAsync(
                "CardMoved", gameId, cardType, cardImagePath, fromTag, toTag);
        }

        // ---------- CARD EVENTS ----------

        public void OnCardMoved(Action<string, string, string, string> handler)
        {
            _connection.On("CardMoved", (string cardType, string cardImagePath, string fromTag,string toTag) =>
            {
                handler(cardType, cardImagePath, fromTag, toTag);
            });
        }
        #endregion
    }
}
