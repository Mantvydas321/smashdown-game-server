using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Smashdown.API;

public class SmashDownHub : Hub
{
    private const string PlayerGroup = "players";
    private const string ServerGroup = "server";
    
    private static readonly ConcurrentDictionary<string, string> Players = new();
    
    private readonly ILogger<SmashDownHub> _logger;
    private readonly Random _random = new Random();
    
    public SmashDownHub(ILogger<SmashDownHub> logger)
    {
        _logger = logger;
    }

    public void ServerJoin()
    {
        _logger.LogInformation("Server joined");
        Groups.AddToGroupAsync(Context.ConnectionId, ServerGroup);
    }

    public void PlayerJoin(string playerName)
    {
        _logger.LogInformation($"Player '{playerName}' joined");
        Players[Context.ConnectionId] = playerName;
        Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup);
    }
    
    public int ServerGetPlayerCount()
    {
        return Players.Count;
    }

    public List<(string, string)> ServerStartGame()
    {
        // Copy the players
        var players = Players
            .ToArray()
            .Select(s => (s.Value, s.Key))
            .ToList();

        // If there are less than 2 players, return an empty list
        if (players.Count < 2)
        {
            return new List<(string, string)>();
        }
        
        // get max 8 random the players
        var randomPlayers = players
            .OrderBy(_ => _random.Next())
            .Take(8)
            .ToList();
        
        // Send the game start message to the selected players
        foreach (var (id, _) in randomPlayers)
        {
            Clients.User(id).SendAsync("GameStart");
        }

        return randomPlayers;
    }

    public void ServerEndGame()
    {
        Clients.Group("players").SendAsync("GameEnd");
    }
    
    public async Task PlayerUpdate(double x, double y)
    {
        await Clients
            .Group(ServerGroup)
            .SendAsync("Update", Context.ConnectionId, x, y);
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        Players.Remove(Context.ConnectionId, out var name);
        _logger.LogInformation($"Player '{name}' disconnected");
        return Task.CompletedTask;
    }
}