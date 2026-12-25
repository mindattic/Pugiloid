#nullable enable
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ScrapFighter.Server;
using ScrapFighter.Server.Bots;

// Bots for the room server (RSB-T43). Each run starts a server of its own on a free port and stops it afterwards.
//   bout   [--ping 60 --jitter 5 --loss 0.01 --ping2 120]   a whole bout in real time, watched, with a dropped line in it
//          --port 3061 plays it on a server that's already running on this machine instead
//   spar   [--port 3061 --ping 60 --seconds 420]            opens a room and boxes the first person to join it
//   checks                                                  passwords, versions, nonsense, limits, leaving and dropping
//   fair   [--bouts 200]                                    the fairness tables, in the lab: no sockets, no waiting
//   live   [--rooms 6 --seconds 60]                         the same table over real sockets
//   fake   [--bouts 200]                                    what a player gains by making their line look slow
double Opt(string name, double otherwise)
{
    int i = Array.IndexOf(args, "--" + name);
    return i >= 0 && i + 1 < args.Length ? double.Parse(args[i + 1], CultureInfo.InvariantCulture) : otherwise;
}
string what = args.Length > 0 ? args[0] : "";
if (what == "fair") { Lab.Fairness((int)Opt("bouts", 200)); return 0; }
if (what == "fake") { Lab.Faking((int)Opt("bouts", 200)); return 0; }
if (what is not ("bout" or "spar" or "checks" or "live"))
{
    Console.WriteLine("bout | spar | checks | fair | live | fake   (see the top of Program.cs)");
    return 1;
}

if (what == "bout" && Opt("port", 0) is > 0 and double running)
{
    Slow.Wake();
    return Live.Bout((int)running, new Wire(Opt("ping", 60), 5, 0.01), new Wire(Opt("ping2", 120), 5, 0.01)) ? 0 : 1;
}
var free = new TcpListener(IPAddress.Loopback, 0);
free.Start();
int port = what == "spar" ? (int)Opt("port", 3061) : ((IPEndPoint)free.LocalEndpoint).Port;
free.Stop();
await using WebApplication app = GameServer.Build("127.0.0.1", port);
await app.StartAsync();
Hall hall = app.Services.GetRequiredService<Hall>();
hall.Limits.AtOnce = 10_000;
Slow.Wake();
bool ok = true;
if (what == "spar") ok = Live.Spar(port, new Wire(Opt("ping", 60), 5), Opt("seconds", 420));
else if (what == "bout")
{
    double ping = Opt("ping", 60), jitter = Opt("jitter", 5), loss = Opt("loss", 0.01);
    ok = Live.Bout(port, new Wire(ping, jitter, loss), new Wire(Opt("ping2", 120), jitter, loss));
}
else if (what == "checks") ok = await Checks.Run(port, hall);
else Live.Fairness(port, (int)Opt("rooms", 6), Opt("seconds", 60));
Console.WriteLine("healthz: " + await new HttpClient().GetStringAsync($"http://127.0.0.1:{port}/healthz"));
await app.StopAsync();
return ok ? 0 : 1;
