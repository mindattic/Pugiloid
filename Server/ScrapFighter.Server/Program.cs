#nullable enable
using ScrapFighter.Server;

// The room server (RSB-T43). HOST and PORT say where to listen; on the box it's loopback, behind Caddy.
string host = Environment.GetEnvironmentVariable("HOST") ?? "127.0.0.1";
int port = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out int p) ? p : 3061;
WebApplication app = GameServer.Build(host, port);
Console.WriteLine($"Scrap Fighter rooms: ws://{host}:{port}/ws");
app.Run();
