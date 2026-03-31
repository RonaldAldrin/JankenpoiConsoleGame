using System.Data;
using System.Net.WebSockets;
using static System.Console;
using System;
using System.Threading.Tasks;

namespace Jankenpoi_Server;

public class Program
{
    public static async Task Main()
    {
        var server = new WebSocketServer("http://localhost:5000/ws/");
        await server.StartAsync();
    }
}

