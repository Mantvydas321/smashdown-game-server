using Microsoft.AspNetCore.SignalR;
using Smashdown.API.Database;

namespace Smashdown.API;

public class SmashDownHub : Hub
{
    private const string PlayerGroup = "players";
    private const string ServerGroup = "server";
    private const string NameContextKey = "Name";

    private readonly ILogger<SmashDownHub> _logger;
    private readonly DatabaseContext _context;

    public SmashDownHub(ILogger<SmashDownHub> logger, DatabaseContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task ServerJoin()
    {
        _logger.LogInformation("Server '{ConnectionId}' joined", Context.ConnectionId);
        await Groups.AddToGroupAsync(Context.ConnectionId, ServerGroup);
    }
    
    public async Task ServerGameStart(string gameId, string[] playerIds)
    {
        _logger.LogInformation("Server '{ConnectionId}' staring game '{GameId}' with players '{Players}'", Context.ConnectionId, gameId, playerIds);
        
        // Add server to game group
        await Groups.AddToGroupAsync(Context.ConnectionId, gameId);
        
        // Notify players that the game has started
        await Task.WhenAll(playerIds.Select(playerId => Clients.Client(playerId).SendAsync("GameStart", gameId)));
    }
    
    public async Task ServerEndGame(string gameId)
    {
        _logger.LogInformation("Server '{ConnectionId}' ending game '{GameId}'", Context.ConnectionId, gameId);
        
        // Remove server from game group
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, gameId);
        
        // Notify players that the game has ended
        await Clients.Group(PlayerGroup).SendAsync("GameEnd", gameId);
    }

    public async Task PlayerJoin(string playerName, string phoneNumber)
    {
        _logger.LogInformation("Player '{ConnectionId}' with name '{Name}' and phone number '{PhoneNumber}' joined", Context.ConnectionId, playerName, phoneNumber);
        Context.Items[NameContextKey] = playerName;
        await Groups.AddToGroupAsync(Context.ConnectionId, PlayerGroup);

        var user = new UserEntity()
        {
            Username = playerName,
            PhoneNumber = phoneNumber
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
    }

    public async Task PlayerReady(string playerName)
    {
        await Clients.Group(ServerGroup).SendAsync("PlayerReady", Context.ConnectionId, playerName);
    }

    public async Task PlayerUpdate(string gameId, float x, float y)
    {
        // Send the player's position to game group
        await Clients
            .Group(gameId)
            .SendAsync("Update", Context.ConnectionId, gameId, x, y);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        Context.Items.TryGetValue(NameContextKey, out var name);
        _logger.LogInformation("'Connection {ConnectionId}' with name '{Name}' disconnected", Context.ConnectionId, name);
        await Clients.Group(ServerGroup).SendAsync("PlayerDisconnected", Context.ConnectionId);
    }
}