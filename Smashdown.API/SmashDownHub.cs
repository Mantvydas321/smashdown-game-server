using Microsoft.AspNetCore.SignalR;

namespace Smashdown.API;

public class SmashDownHub : Hub
{
    private readonly ILogger<SmashDownHub> _logger;

    public SmashDownHub(ILogger<SmashDownHub> logger)
    {
        _logger = logger;
    }
    
    public void RegisterPlayer(string playerName)
    {
        _logger.LogInformation($"Player {playerName} has connected");
    }
    
    public void UpdatePlayer(string playerName, double x, double y)
    {
        _logger.LogInformation($"Player {playerName} has connected and is at position {x}, {y}");
    }
}