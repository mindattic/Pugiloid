#nullable enable
using System.Net;
using System.Net.WebSockets;

namespace ScrapFighter.Server;

/// <summary>The web end of it: one WebSocket to a player, and a health check.</summary>
public static class GameServer
{
    public static WebApplication Build(string host, int port)
    {
        WebApplicationBuilder b = WebApplication.CreateSlimBuilder();
        b.Logging.SetMinimumLevel(LogLevel.Warning);
        b.WebHost.UseUrls($"http://{host}:{port}");
        b.WebHost.ConfigureKestrel(k => k.Limits.MaxConcurrentUpgradedConnections = Limits.Connections);
        b.Services.AddSingleton<Hall>();
        b.Services.AddHostedService(s => s.GetRequiredService<Hall>());
        WebApplication app = b.Build();
        Hall hall = app.Services.GetRequiredService<Hall>();

        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(10) });
        app.MapGet("/healthz", () => Results.Text(hall.Health, "application/json"));
        app.Map("/ws", async (HttpContext c) =>
        {
            // The game sends no Origin. A browser always does, and no web page has any business here.
            if (!c.WebSockets.IsWebSocketRequest || c.Request.Headers.ContainsKey("Origin"))
            {
                c.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
            string from = AddressOf(c);
            if (!hall.Limits.Enter(from))
            {
                c.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                return;
            }
            try
            {
                using WebSocket ws = await c.WebSockets.AcceptWebSocketAsync();
                await new Person(hall, ws).Run(c.RequestAborted);
            }
            finally { hall.Limits.Exit(from); }
        });
        return app;
    }

    /// <summary>Who's calling. Caddy is on this machine and adds the caller's address last; anything before that is only what they claim.</summary>
    static string AddressOf(HttpContext c)
    {
        IPAddress? a = c.Connection.RemoteIpAddress;
        if (a != null && IPAddress.IsLoopback(a))
        {
            string last = c.Request.Headers["X-Forwarded-For"].ToString().Split(',')[^1].Trim();
            if (IPAddress.TryParse(last, out IPAddress? real)) a = real;
        }
        if (a == null) return "?";
        if (a.IsIPv4MappedToIPv6) a = a.MapToIPv4();
        // One home has a whole /64 of IPv6.
        return a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 ? Convert.ToHexString(a.GetAddressBytes(), 0, 8) : a.ToString();
    }
}
