using System.Net.WebSockets; //ASP.NET Сервер :)
using System.Text;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseWebSockets();

var clients = new ConcurrentDictionary<Guid, WebSocket>();

app.Map("/chat", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var socket = await context.WebSockets.AcceptWebSocketAsync();
    var id = Guid.NewGuid();
    clients[id] = socket;

    Console.WriteLine($"Client connected: {id}");

    var buffer = new byte[1024];

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);

            if (result.MessageType == WebSocketMessageType.Close)
                break;

            var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
            var data = Encoding.UTF8.GetBytes($"[{id}]: {message}");

            foreach (var client in clients.Values)
            {
                if (client.State == WebSocketState.Open)
                {
                    await client.SendAsync(
                        data,
                        WebSocketMessageType.Text,
                        true,
                        CancellationToken.None);
                }
            }
        }
    }
    finally
    {
        clients.TryRemove(id, out _);
        await socket.CloseAsync(
            WebSocketCloseStatus.NormalClosure,
            "Closed",
            CancellationToken.None);

        Console.WriteLine($"Client disconnected: {id}");
    }
});

app.Run("http://localhost:5000");
