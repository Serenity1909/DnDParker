using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Threading.Tasks;
using DnDParker.Shared.Models;

namespace DnDParker.Core.Services
{
    public class SignalRService
    {
        private HubConnection _connection;

        public event Action<Item>? ItemAdded;
        public event Action<Item>? ItemUpdated;
        public event Action<int>? ItemDeleted;

        public SignalRService(string apiUrl)
        {
            _connection = new HubConnectionBuilder()
                .WithUrl($"{apiUrl}/hub")
                .WithAutomaticReconnect()
                .Build();

            _connection.On<Item>("ItemAdded", item => ItemAdded?.Invoke(item));
            _connection.On<Item>("ItemUpdated", item => ItemUpdated?.Invoke(item));
            _connection.On<int>("ItemDeleted", id => ItemDeleted?.Invoke(id));
        }

        public async Task StartAsync()
        {
            await _connection.StartAsync();
        }
    }
}
