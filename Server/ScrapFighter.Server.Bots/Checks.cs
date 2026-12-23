#nullable enable
using System.Net.WebSockets;
using System.Text;

namespace ScrapFighter.Server.Bots;

/// <summary>Everything a room has to get right that isn't boxing. Each one says what it saw.</summary>
public static class Checks
{
    static int failed;

    static void Say(string what, bool ok, string saw = "")
    {
        if (!ok) failed++;
        Console.WriteLine($"  {(ok ? "ok  " : "FAIL")} {what}{(saw == "" ? "" : "  [" + saw + "]")}");
    }

    static RobotPlan Rivet => new() { name = "Bot", @base = "RIVET" };

    /// <summary>A bare socket, for saying things NetClient never would.</summary>
    sealed class Raw : IDisposable
    {
        public readonly ClientWebSocket Ws = new();
        readonly byte[] buffer = new byte[65536];
        public async Task<bool> Open(int port, string? origin = null)
        {
            if (origin != null) Ws.Options.SetRequestHeader("Origin", origin);
            try { await Ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}/ws"), new CancellationTokenSource(5000).Token); return true; }
            catch (WebSocketException) { return false; }
        }
        public Task Say(string s) => Ws.SendAsync(Encoding.UTF8.GetBytes(s), WebSocketMessageType.Text, true, new CancellationTokenSource(5000).Token);
        public Task Hello() => Say($"{{\"t\":\"hello\",\"v\":{Protocol.Version},\"name\":\"Raw\"}}");

        /// <summary>Listens until a message of that name, or the line closes ("closed"), or it gets bored ("nothing").</summary>
        public async Task<string> Hear(string type, double seconds = 3)
        {
            var bored = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
            try
            {
                while (true)
                {
                    WebSocketReceiveResult r = await Ws.ReceiveAsync(buffer, bored.Token);
                    if (r.MessageType == WebSocketMessageType.Close) return "closed";
                    string s = Encoding.UTF8.GetString(buffer, 0, r.Count);
                    if (s.Contains($"\"t\":\"{type}\"")) return s;
                }
            }
            catch (OperationCanceledException) { return "nothing"; }
            catch (WebSocketException) { return "closed"; }
        }
        public void Dispose() => Ws.Dispose();
    }

    public static async Task<bool> Run(int port, Hall hall)
    {
        failed = 0;
        Console.WriteLine("Messages and versions");
        using (var r = new Raw())
        {
            await r.Open(port);
            await r.Say("{\"t\":\"hello\",\"v\":999}");
            string no = await r.Hear("no");
            Say("an old or new game is told to update, and let go", no.Contains("Update Scrap Fighter") && await r.Hear("x") == "closed", no);
        }
        using (var r = new Raw()) { await r.Open(port); await r.Say("{\"t\":\"create\"}"); Say("anything before hello closes the line", (await r.Hear("no")).Contains("badMessage") && await r.Hear("x") == "closed"); }
        using (var r = new Raw()) Say("a web page can't connect", !await r.Open(port, "https://example.com"));
        using (var r = new Raw())
        {
            await r.Open(port);
            await r.Hello();
            foreach (string s in new[] { "not json", "[]", "{}", "{\"t\":5}", "{\"t\":\"in\",\"k\":\"x\",\"x\":1e99}", "{\"t\":\"join\",\"id\":{\"a\":[1]}}", "{\"t\":\"create\",\"robot\":{\"base\":\"NOBODY\"}}",
                         "{\"t\":\"create\",\"robot\":{\"base\":\"RIVET\",\"parts\":[[\"Fist0\",\"\"]]}}", "{\"t\":\"hello\",\"name\":\"\\ud800\"}", new string('[', 2000) }) await r.Say(s);
            // And afterwards it can still open a room like anybody else.
            await r.Say("{\"t\":\"create\",\"robot\":{\"base\":\"RIVET\"}}");
            string seat = await r.Hear("seat");
            Say("ten kinds of nonsense do no harm, and the line still works", seat.Contains("\"seat\":0"));
        }
        using (var r = new Raw()) { await r.Open(port); await r.Hello(); await r.Say("{\"t\":\"ready\",\"x\":\"" + new string('a', 5000) + "\"}"); Say("a message over 4 KB closes the line", await r.Hear("zz", 4) == "closed"); }
        using (var r = new Raw())
        {
            await r.Open(port);
            await r.Hello();
            string saw = "";
            try { for (int i = 0; i < 2000; i++) await r.Say("{\"t\":\"in\",\"k\":1,\"h\":0}"); } catch (Exception e) when (e is WebSocketException or OperationCanceledException) { saw = "cut off while sending"; }
            Say("two thousand messages at once close the line", saw != "" || await r.Hear("zz", 4) == "closed", saw);
        }
        using (var r = new Raw())
        {
            await r.Open(port);
            await r.Hello();
            for (int i = 0; i < 14; i++) await r.Say("{\"t\":\"watch\",\"id\":\"1\"}");
            string s = "";
            for (int i = 0; i < 14 && !s.Contains("tooFast"); i++) s = await r.Hear("no");
            Say("asking for rooms too fast is refused", s.Contains("tooFast"));
        }
        hall.Limits.AtOnce = Limits.PerAddress;
        var many = new List<Raw>();
        int let = 0;
        for (int i = 0; i < Limits.PerAddress + 5; i++) { var r = new Raw(); many.Add(r); if (await r.Open(port)) let++; }
        foreach (Raw r in many) r.Dispose();
        hall.Limits.AtOnce = 10_000;
        Say("one address can't have every line", let is > 0 and <= Limits.PerAddress, $"{let} of {many.Count} let in");

        Console.WriteLine("Rooms");
        using (var crowd = new Crowd())
        {
            Player a = crowd.Add(new Player(port, "Ann", new Wire(20))), b = crowd.Add(new Player(port, "Bob", new Wire(20))), c = crowd.Add(new Player(port, "Cat"));
            crowd.Until(() => a.Net.ClockReady && b.Net.ClockReady && c.Net.ClockReady, 5);
            a.Net.Create("Private", "secret", Rivet);
            crowd.Until(() => a.Seat == 0 && c.Lobby.List("rooms").Any(r => r.Text("id") == a.Net.RoomId), 3);
            string id = a.Net.RoomId;
            Message line = c.Lobby.List("rooms").FirstOrDefault(r => r.Text("id") == id);
            Say("a password room is in the list, marked locked, without its password", line.Yes("locked") && line.Text("pass") == "" && line.Text("owner") == "Ann", id);
            b.Net.Join(id, "wrong", Rivet);
            crowd.Until(() => b.Heard.Count > 0, 3);
            b.Net.Join(id, "secret", Rivet);
            crowd.Until(() => b.Heard.Count > 1, 3);
            Say("a wrong password is refused, and the next try has to wait", b.Heard.SequenceEqual(["no:wrongPassword", "no:tooFast"]), string.Join(", ", b.Heard));
            crowd.For(1.1);
            b.Net.Join(id, "secret", Rivet);
            Say("the right one gets in", crowd.Until(() => b.Seat == 1, 3));
            c.Net.Join(id, "secret", Rivet);
            crowd.Until(() => c.Heard.Count > 0, 3);
            Say("a third fighter is told it's full", c.Heard.LastOrDefault() == "no:roomFull");
            c.Net.Watch(id, "secret");
            crowd.Until(() => c.Counts.ContainsKey(Protocol.Room), 3);
            a.Net.Ready(true); b.Net.Ready(true);
            Say("the bout starts when both are ready", crowd.Until(() => a.StartAt > 0 && b.StartAt > 0, 5));
            crowd.For(1);
            a.Net.Leave();
            Say("leaving in the middle is a forfeit", crowd.Until(() => b.Result != "", 3), b.Result);
            Say("the watcher hears it a second later", crowd.Until(() => c.Result != "", 3), $"{c.ResultAt - b.ResultAt:0} ms");
            Say("the corner is free again", crowd.Until(() => b.Room.Text("last") != "" && b.Room.List("corners").Length == 2 && !b.Room.List("corners")[0].Any, 3));
            b.Net.Leave();
            Say("when the last fighter leaves the room closes and the watcher is told", crowd.Until(() => c.Heard.Contains("left:roomClosed"), 3));
        }

        Console.WriteLine("Lines that drop");
        using (var crowd = new Crowd())
        {
            Player a = crowd.Add(new Player(port, "Ann", new Wire(20))), b = crowd.Add(new Player(port, "Bob", new Wire(20)));
            Player c = crowd.Add(new Player(port, "Cat", new Wire(20))), d = crowd.Add(new Player(port, "Dee", new Wire(20))), w = crowd.Add(new Player(port, "Wat"));
            crowd.Until(() => new[] { a, b, c, d, w }.All(p => p.Net.ClockReady), 5);
            a.Net.Create("", "", Rivet);
            c.Net.Create("", "", Rivet);
            crowd.Until(() => a.Seat == 0 && c.Seat == 0, 3);
            string one = a.Net.RoomId, two = c.Net.RoomId;
            b.Net.Join(one, "", Rivet);
            d.Net.Join(two, "", Rivet);
            w.Net.Watch(two, "");
            crowd.Until(() => b.Seat == 1 && d.Seat == 1, 3);
            foreach (Player p in new[] { a, b, c, d }) p.Net.Ready(true);
            crowd.Until(() => b.StartAt > 0 && d.StartAt > 0, 5);
            crowd.For(5);
            double cut = crowd.Ms;
            b.Cut();
            c.Cut();
            d.Cut();
            bool held = crowd.Until(() => a.Counts.GetValueOrDefault("Phase") >= 4, 4);
            Say("the bout stops for a dropped line", held);
            bool over = crowd.Until(() => a.Result != "", 25);
            Say("after 20 s away it's a forfeit", over && Math.Abs(a.ResultAt - cut - 20_000) < 1500, $"{a.Result} after {(a.ResultAt - cut) / 1000:0.0} s");
            Say("with both gone the bout ends too, and the watcher is told", crowd.Until(() => w.Result != "", 5), w.Result);
            bool closed = crowd.Until(() => w.Heard.Contains("left:roomClosed"), 50);
            Say("and the empty room closes after a minute", closed && Math.Abs(crowd.Ms - cut - 60_000) < 2500, $"{(crowd.Ms - cut) / 1000:0} s");
            b.Net.Dispose();
            string token = b.Net.Token;
            b.Seat = -1;
            b.Dial();
            b.Net.Rejoin(one, "00");
            crowd.Until(() => b.Heard.Count > 0, 5);
            Say("a made-up token gets nobody's corner", b.Heard.LastOrDefault() == "no:seatGone" && b.Seat == -1 && token.Length == 32);
        }
        Console.WriteLine(failed == 0 ? "All as they should be." : failed + " FAILED");
        return failed == 0;
    }
}
