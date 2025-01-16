using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Smashdown.API;

public class SmashDownHub : Hub
{
    private const string PlayerGroup = "players";
    private const string ServerGroup = "server";

    private readonly ILogger<SmashDownHub> _logger;
    private static readonly ConcurrentDictionary<string, string> Players = new();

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

    public void GetPlayers()
    {
        var players = Players.ToArray();
        Clients.Caller.SendCoreAsync("Players", [players]);
    }

    public async Task PlayerUpdate(double x, double y)
    {
        await Clients
            .Group(ServerGroup)
            .SendCoreAsync(
                "Update",
                [Context.ConnectionId, x, y]
            );
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        Players.Remove(Context.ConnectionId, out var name);
        _logger.LogInformation($"Player '{name}' disconnected");
        return Task.CompletedTask;
    }
}