using System.Net.WebSockets;
using System.Text;

namespace Jankenpoi_Client;

class Program
{
    static async Task Main()
    {
        using var ws = new ClientWebSocket();
        await ws.ConnectAsync(new Uri("ws://localhost:5000/ws/"), CancellationToken.None);

        var buffer = new byte[4096];

        try
        {
            while (true)
            {
                var result = await ws.ReceiveAsync(buffer, CancellationToken.None);
                string msg = Encoding.UTF8.GetString(buffer, 0, result.Count);

                Console.Clear();
                Console.WriteLine(msg);


                if (msg.Contains("doesn't want a rematch") || msg.Contains("Both players don't want a rematch"))
                {
                    Console.WriteLine(msg);
                    Console.WriteLine("Press Enter to quit...");
                    Console.ReadLine();
                    return; 
                }


                if (msg.Contains("Wins!") && msg.Contains("Do you want a REMATCH?"))
                {
                    Console.Write("Y/N: ");
                    string input = (Console.ReadLine() ?? "").Trim().ToUpper();

                    string send = input == "Y" ? "REMATCH" : "QUIT";

                    var sendBytes = Encoding.UTF8.GetBytes(send);
                    await ws.SendAsync(sendBytes, WebSocketMessageType.Text, true, CancellationToken.None);
                    continue;
                }


                if (!msg.Contains("Waiting for players to choose")) continue;

                int row = ReadInt("Row (1-10): ", 1, 10) - 1;
                int col = ReadInt("Col (1-10): ", 1, 10) - 1;
                string token = ReadToken();

                string move = $"{row},{col},{token}";
                var bytes = Encoding.UTF8.GetBytes(move);

                await ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        catch (WebSocketException)
        {
            Console.WriteLine("Connection closed by server.");
            Console.WriteLine("Connection closed by server.");
            Console.WriteLine("Press Enter to exit...");
            Console.ReadLine();
            return; 
        }
        catch (Exception ex)
        {
            Console.WriteLine("Unexpected error: " + ex.Message);
        }
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            if (int.TryParse(Console.ReadLine(), out int val) && val >= min && val <= max) return val;

            Console.WriteLine("Invalid input!");
        }
    }

    static string ReadToken()
    {
        while (true)
        {
            Console.Write("Token (Rock/Paper/Scissors): ");
            string input = (Console.ReadLine() ?? "").Trim().ToLower();

            if (input == "rock") return "Rock";
            if (input == "paper") return "Paper";
            if (input == "scissors") return "Scissors";

            Console.WriteLine("Invalid choice!");
        }
    }
}