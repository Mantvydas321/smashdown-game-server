using Microsoft.AspNetCore.SignalR.Client;

namespace Smashdown.CLI;

class Game
{
    public Guid Id { get; }
    public Dictionary<string, string> Players { get; } = new();

    public Game()
    {
        Id = Guid.NewGuid();
    }
}

class Program
{
    private static Game? game = null;

    static async Task Main(string[] args)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl("http://localhost:5171/signalr")
            .WithAutomaticReconnect()
            .Build();

        Console.WriteLine("Connecting to server...");

        await connection.StartAsync();

        await connection.InvokeAsync("ServerJoin");
        
        Console.WriteLine("Connected to server!");

        connection.On<string, string, string>("PlayerJoinGame", (connectionId, gameId, playerName) =>
        {
            if (game != null && game.Id.ToString() == gameId)
            {
                Console.WriteLine($"Player '{playerName}' joined game '{gameId}' with connection '{connectionId}'");
                game.Players[connectionId] = playerName;
            }
            else
            {
                Console.WriteLine($"Player '{playerName}' tried to join game '{gameId}' but it doesn't exist");
            }
        });

        connection.On<string, string, float, float>("Update", (connectionId, gameId, x, y) =>
        {
            if (game != null && game.Id.ToString() == gameId)
            {
                var playerName = game.Players.GetValueOrDefault(connectionId, connectionId);
                Console.WriteLine($"Player '{playerName}' in game '{gameId}' updated to position ({x}, {y})");
            }
            else
            {
                Console.WriteLine($"Player '{connectionId}' tried to update game '{gameId}' but it doesn't exist");
            }
        });


        while (true)
        {
            game = new Game();

            Console.WriteLine("Creating new game with ID: " + game.Id);

            while (game.Players.Count < 2)
            {
                // Announce a new game
                await connection.InvokeAsync("ServerGameNew", game.Id.ToString());

                Console.WriteLine("Waiting for players to join...");
                await Task.Delay(TimeSpan.FromSeconds(10));
            }

            var playerIds = game.Players.Keys.ToArray();

            Console.WriteLine("Starting game with players:" + string.Join(", ", game.Players.Values));
            await connection.InvokeAsync("ServerGameStart", game.Id.ToString(), playerIds);
            
            Console.WriteLine("Game started!");
            await Task.Delay(TimeSpan.FromSeconds(10));
            Console.WriteLine("Ending game...");
            
            await connection.InvokeAsync("ServerEndGame", game.Id.ToString());
            
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
}