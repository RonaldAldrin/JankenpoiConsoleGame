using System.Net;
using System.Net.WebSockets;
using System.Text;

namespace Jankenpoi_Server;

public class WebSocketServer
{
    private readonly HttpListener listener;
    private readonly List<(WebSocket ws, char player, bool hasMoved)> clients = new();
    private readonly GameManager game = new();
    private char nextPlayer = '1';

   
    private readonly Dictionary<char, string> rematchVotes = new();
    public WebSocketServer(string url)
    {
        listener = new HttpListener();
        listener.Prefixes.Add(url);
    }

    public async Task StartAsync()
    {
        listener.Start();
        Console.WriteLine("Server started...");

        while (true)
        {
            var context = await listener.GetContextAsync();
            if (!context.Request.IsWebSocketRequest) continue;

            var wsContext = await context.AcceptWebSocketAsync(null);
            var socket = wsContext.WebSocket;

            char assignedPlayer = nextPlayer++;
            lock (clients) clients.Add((socket, assignedPlayer, false));

            Console.WriteLine($"Player {assignedPlayer} connected");

            await BroadcastState();

            _ = HandleClient(socket, assignedPlayer);
        }
    }

    private async Task HandleClient(WebSocket socket, char player)
    {
        var buffer = new byte[1024];

        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
                string msg = Encoding.UTF8.GetString(buffer, 0, result.Count);

                if (msg == "REMATCH" || msg == "QUIT")
                {
                    lock (clients)
                    {
                        rematchVotes[player] = msg;

                        // wait until everyone votes
                        if (rematchVotes.Count == clients.Count)
                        {
                            if (rematchVotes.All(kv => kv.Value == "REMATCH"))
                            {
                                rematchVotes.Clear();
                                game.ResetGame();

                                // reset move flags
                                for (int i = 0; i < clients.Count; i++)
                                {
                                    var c = clients[i];
                                    clients[i] = (c.ws, c.player, false);
                                }

                                _ = BroadcastState(); 
                            }
                            else
                            {

                                string message;

                                bool allQuit = rematchVotes.All(kv => kv.Value == "QUIT");

                                if (allQuit)
                                {
                                    message = "Both players don't want a rematch. Press Enter to quit.";
                                }
                                else
                                {
                                    var quitter = rematchVotes.First(kv => kv.Value == "QUIT").Key;
                                    message = $"Player {quitter} doesn't want a rematch. Press Enter to quit.";
                                }

                                // send SAME message to all clients
                                foreach (var c in clients)
                                {
                                    if (c.ws.State == WebSocketState.Open)
                                    {
                                        var bytes = Encoding.UTF8.GetBytes(message);
                                        _ = c.ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
                                    }
                                }

                                clients.Clear();
                            }
                        }
                    }
                    continue; 
                }



                var parts = msg.Split(',');
                if (parts.Length != 3) continue;

                int row = int.Parse(parts[0]);
                int col = int.Parse(parts[1]);
                Token token = Enum.Parse<Token>(parts[2], true);

                bool bothReady = false;

                lock (clients)
                {
                    if (clients.Count < 2) continue;

                    var c = clients.First(x => x.player == player);

                    if (c.hasMoved) continue;

                    if (!game.PlaceMove(row, col, token, player)) continue;

                    for (int i = 0; i < clients.Count; i++)
                    {
                        if (clients[i].player == player)
                        {
                            clients[i] = (clients[i].ws, clients[i].player, true);
                            break;
                        }
                    }

                    bothReady = clients.All(x => x.hasMoved);
                }

              

                if (bothReady)
                {
                    //  NOW place BOTH moves at same time
                    game.ApplyMovesToGrid();

                    await BroadcastState(); 

                    await Task.Delay(1000);

                    game.ResolveRound();

                    var winner = game.GetWinner();  
                    if (winner != null)
                    {
                        await BroadcastGameOver(winner.Value);
                        continue; // stop further moves, wait for REMATCH/QUIT
                    }

                    lock (clients)
                    {
                        for (int i = 0; i < clients.Count; i++)
                        {
                            var c = clients[i];
                            clients[i] = (c.ws, c.player, false);
                        }
                    }

                    await BroadcastState();
                }
                else
                {
                    // do nothing
                }
            }
        }
        catch { }

        lock (clients)
        {
            clients.RemoveAll(c => c.ws == socket);
        }

        Console.WriteLine($"Player {player} disconnected");

        await BroadcastState();
    }

    private async Task BroadcastState()
    {
        string status;

        lock (clients)
        {
            if (clients.Count < 2)
            {
                status = "Waiting for other player...";
            }
            else if (!game.BothPlayersMoved())
            {
                status = "Waiting for players to choose...";
            }
            else status = "Resolving round...";
        }

        string grid = game.Grid.GetGridString() + $"\nP1:{game.Player1Score} P2:{game.Player2Score}\n" + status;

        var bytes = Encoding.UTF8.GetBytes(grid);

        List<Task> tasks = new();

        lock (clients)
        {
            foreach (var c in clients)
            {
                // Rename variables to avoid conflicts
                string clientStatus;
                if (clients.Count < 2)
                {
                    clientStatus = "Waiting for other player...";
                }
                else if (!game.BothPlayersMoved())
                {
                    clientStatus = "Waiting for players to choose...";
                }
                else clientStatus = "Resolving round...";


                // Personalized grid for this client
                string clientGrid = game.Grid.GetGridString() + $"\nP1:{game.Player1Score} P2:{game.Player2Score}" + $"\nYou are: Player {c.player}\n" + clientStatus;

                var clientBytes = Encoding.UTF8.GetBytes(clientGrid);

                if (c.ws.State == WebSocketState.Open)
                {
                    tasks.Add(c.ws.SendAsync(clientBytes, WebSocketMessageType.Text, true, CancellationToken.None));
                }
                    

            }
        }

        await Task.WhenAll(tasks);
    }

    private async Task BroadcastGameOver(char winner)
    {
        List<Task> tasks = new();

        lock (clients)
        {
            foreach (var c in clients)
            {
                string msg = game.Grid.GetGridString() +  $"\nP1:{game.Player1Score} P2:{game.Player2Score}\n" +  $" Player {winner} Wins!\n" +  $"Do you want a REMATCH? (Y/N)";

                var bytes = Encoding.UTF8.GetBytes(msg);

                if (c.ws.State == WebSocketState.Open)
                {
                    tasks.Add(c.ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None));
                }
                   
            }
        }

        await Task.WhenAll(tasks);
    }
}