using Microsoft.AspNetCore.SignalR;

namespace Smashdown.API;

public class SmashDownHub : Hub
{
    private const string PlayerGroup = "players";
    private const string ServerGroup = "server";
    private const string NameContextKey = "Name";

    private readonly ILogger<SmashDownHub> _logger;

    public SmashDownHub(ILogger<SmashDownHub> logger)
    {
        _logger = logger;
    }

    public async Task ServerJoin()
    {
        _logger.LogInformation("Server '{ConnectionId}' joined", Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, ServerGroup);
    }

    public async Task ServerGameNew(string gameId)
    {
        _logger.LogInformation("Server '{ConnectionId}' creating new game '{GameId}'", Context.ConnectionId, gameId);
        await Clients.Group(PlayerGroup).SendAsync("GameNew", gameId);
    }
    
    public async Task ServerGameStart(string gameId, string[] playerIds)
    {
        _logger.LogInformation("Server '{ConnectionId}' staring game '{GameId}' with players '{Players}'", Context.ConnectionId, gameId, playerIds);
        await Task.WhenAll(playerIds.Select(playerId => Clients.Client(playerId).SendAsync("GameStart", gameId)));
    }
    
    public async Task ServerEndGame(string gameId)
    {
        _logger.LogInformation("Server '{ConnectionId}' ending game '{GameId}'", Context.ConnectionId, gameId);
        await Clients.Group(PlayerGroup).SendAsync("GameEnd", gameId);
    }

    public async Task PlayerJoin(string playerName, string phoneNumber)
    {
        _logger.LogInformation("Player '{ConnectionId}' with name '{Name}' and phone number '{PhoneNumber}' joined", Context.ConnectionId, playerName, phoneNumber);
        Context.Items[NameContextKey] = playerName;
        await Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup);
        //TODO save name and phoneNumber to database
    }

    public async Task PlayerJoinGame(string gameId, string playerName)
    {
        _logger.LogInformation("Player '{ConnectionId}' with name '{Name}' joined game '{GameId}'", Context.ConnectionId, playerName, gameId);
        await Clients.Group(ServerGroup).SendAsync("PlayerJoinGame", Context.ConnectionId, gameId, playerName);
    }

    public async Task PlayerUpdate(string gameId, float x, float y)
    {
        await Clients
            .Group(ServerGroup)
            .SendAsync("Update", Context.ConnectionId, gameId, x, y);
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        Context.Items.TryGetValue(NameContextKey, out var name);
        _logger.LogInformation("'Connection {ConnectionId}' with name '{Name}' disconnected", Context.ConnectionId, name);
        return Task.CompletedTask;
    }
}