using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Smashdown.API;

public class SmashDownHub : Hub
{
    private const string PlayerGroup = "players";
    private const string ServerGroup = "server";
    
    private static readonly ConcurrentDictionary<string, string> Players = new();
    private readonly ILogger<SmashDownHub> _logger;
    
    public SmashDownHub(ILogger<SmashDownHub> logger)
    {
        _logger = logger;
    }

    public void ServerJoin()
    {
        _logger.LogInformation("Server {ConnectionId} joined", Context.ConnectionId);
        Groups.AddToGroupAsync(Context.ConnectionId, ServerGroup);
    }

    public void PlayerJoin(string playerName)
    {
        _logger.LogInformation("Player {ConnectionId} with name '{Name}' joined", Context.ConnectionId, playerName);
        Players[Context.ConnectionId] = playerName;
        Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup);
    }
    
    public List<(string, string)> ServerGetPlayers()
    {
        _logger.LogInformation("Server {ConnectionId} requested players", Context.ConnectionId);
        return Players
            .ToArray()
            .Select(s => (s.Value, s.Key))
            .ToList();
    }

    public void ServerStartGame(string[] playerIds)
    {
        _logger.LogInformation("Server {ConnectionId} started game for players {PlayerIds}", Context.ConnectionId, playerIds);
        foreach (var id in playerIds)
        {
            Clients.User(id).SendAsync("GameStart");
        }
    }

    public void ServerEndGame()
    {
        _logger.LogInformation("Server {ConnectionId} ended game", Context.ConnectionId);
        Clients.Group(PlayerGroup).SendAsync("GameEnd");
    }
    
    public async Task PlayerUpdate(double x, double y)
    {
        _logger.LogInformation("Player {ConnectionId} updated position to ({X}, {Y})", Context.ConnectionId, x, y);
        await Clients
            .Group(ServerGroup)
            .SendAsync("Update", Context.ConnectionId, x, y);
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        Players.Remove(Context.ConnectionId, out var name);
        _logger.LogInformation("Player {ConnectionId} with name '{Name}' disconnected", Context.ConnectionId, name);
        return Task.CompletedTask;
    }
}