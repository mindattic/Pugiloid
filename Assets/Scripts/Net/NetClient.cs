using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace ScrapJockey
{
    /// <summary>
    /// A copy of the server's clock (RSB-T43). Each ping says what time it was there and how long the quickest message takes;
    /// the least delayed of the last few is the nearest to the truth.
    /// </summary>
    public sealed class NetClock
    {
        readonly double[] ahead = new double[16];
        int pings;
        double offset;

        public bool Ready { get { lock (ahead) return pings > 0; } }

        /// <summary>The server's tick at a time by our own clock, in ms.</summary>
        public double At(double ms)
        {
            lock (ahead) return pings == 0 ? 0 : (ms + offset) * Protocol.TicksPerMs;
        }

        public void Pinged(double serverMs, double oneWay, double arrived)
        {
            lock (ahead)
            {
                ahead[pings++ % ahead.Length] = serverMs - arrived;
                double best = double.MinValue;
                for (int i = 0; i < Math.Min(pings, ahead.Length); i++) best = Math.Max(best, ahead[i]);
                offset = best + oneWay;
            }
        }
    }

    /// <summary>
    /// The game's line to the room server (RSB-T43): it connects, keeps a copy of the server's clock, and queues what comes in
    /// for the screens to take when they're ready (RSB-T44). No Unity in it, so the bots that test the server use it too.
    /// Everything but the queue is for one thread, the one that calls Poll.
    ///
    ///   var net = new NetClient();
    ///   net.Connect("wss://...", "NAME");
    ///   each frame: while (net.Poll(out Message m)) ...   then net.Send(input) when the pilot's hands change
    ///
    /// Draw the other fighter's punches so they land at the event's own tick (BoutEvent.OnBy + Wind), and everything else in
    /// a snapshot at its tick plus View. Your own wind-ups can start as they're pressed; what they came to is the server's to say.
    /// </summary>
    public sealed class NetClient : IDisposable
    {
        public enum Line { Off, Connecting, Open, Closed }

        const int MostIn = 64 * 1024;                  // no message from the server is anywhere near this
        readonly ConcurrentQueue<Message> inbox = new ConcurrentQueue<Message>();
        readonly Channel<byte[]> outbox = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(512) { SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite });
        readonly CancellationTokenSource stop = new CancellationTokenSource();
        static readonly double MsPerStamp = 1000.0 / Stopwatch.Frequency;

        volatile Line state = Line.Off;
        volatile string farewell = "";                  // what the server said before it hung up on us
        public Line State => state;
        /// <summary>Why it closed, in words for the player. Empty while it's open, or after Dispose.</summary>
        public string Problem { get; private set; } = "";

        /// <summary>Set by the server's seat message: which room, which corner (-1 is watching) and what to show to get it back.</summary>
        public string RoomId { get; private set; } = "";
        public int Seat { get; private set; } = -1;
        public string Token { get; private set; } = "";
        /// <summary>One way to the server and how far behind it this screen should draw, in ticks, as the server has measured them.</summary>
        public int Delay { get; private set; }
        public int View { get; private set; }
        /// <summary>The line is slower than the fairness rule can make up for.</summary>
        public bool Slow { get; private set; }
        volatile int ping = -1;
        /// <summary>There and back in ms, as the server last measured it, or -1.</summary>
        public int PingMs => ping;

        // ---------------------------------------------------------------- the clock

        readonly NetClock clock = new NetClock();
        static double Ms => Stopwatch.GetTimestamp() * MsPerStamp;

        /// <summary>The server's tick right now, as near as can be told.</summary>
        public double ServerTick => clock.At(Ms);
        public bool ClockReady => clock.Ready;

        // ---------------------------------------------------------------- the line

        public void Connect(string url, string player)
        {
            if (state != Line.Off) throw new InvalidOperationException("One NetClient is one connection.");
            state = Line.Connecting;
            Post(Protocol.Make(Protocol.Hello, w => { w.WriteNumber("v", Protocol.Version); w.WriteString("name", player); }));
            Task.Run(() => Work(new Uri(url)));
        }

        async Task Work(Uri url)
        {
            string problem = "";
            using (var ws = new ClientWebSocket())
            {
                try
                {
                    ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(10);
                    using (var patience = CancellationTokenSource.CreateLinkedTokenSource(stop.Token))
                    {
                        patience.CancelAfter(10000);
                        await ws.ConnectAsync(url, patience.Token).ConfigureAwait(false);
                    }
                    state = Line.Open;
                    Task sending = Send(ws);
                    await Receive(ws).ConfigureAwait(false);
                    outbox.Writer.TryComplete();
                    await sending.ConfigureAwait(false);
                    problem = "The server closed the line.";
                }
                catch (Exception e) when (e is WebSocketException || e is OperationCanceledException || e is IOException || e is ObjectDisposedException)
                {
                    problem = state == Line.Connecting ? "Can't reach the server." : "The line to the server dropped.";
                }
                catch (Exception e)
                {
                    problem = "The line to the server failed: " + e.Message;
                }
            }
            outbox.Writer.TryComplete();
            Problem = stop.IsCancellationRequested ? "" : farewell != "" ? farewell : problem;
            state = Line.Closed;
        }

        async Task Send(ClientWebSocket ws)
        {
            try
            {
                while (await outbox.Reader.WaitToReadAsync(stop.Token).ConfigureAwait(false))
                    while (outbox.Reader.TryRead(out byte[] m))
                        await ws.SendAsync(new ArraySegment<byte>(m), WebSocketMessageType.Text, true, stop.Token).ConfigureAwait(false);
            }
            catch (Exception e) when (e is WebSocketException || e is OperationCanceledException || e is IOException || e is ObjectDisposedException || e is InvalidOperationException)
            {
                // The receiving side finds out too, and says so.
            }
        }

        async Task Receive(ClientWebSocket ws)
        {
            var buffer = new byte[8192];
            var whole = new MemoryStream();
            while (true)
            {
                WebSocketReceiveResult r = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), stop.Token).ConfigureAwait(false);
                double arrived = Ms;
                if (r.MessageType == WebSocketMessageType.Close) return;
                whole.Write(buffer, 0, r.Count);
                if (whole.Length > MostIn) return;
                if (!r.EndOfMessage) continue;
                if (Message.Read(new ReadOnlyMemory<byte>(whole.ToArray()), out Message m)) Take(m, arrived);
                whole.SetLength(0);
            }
        }

        // Pings are answered here and not in Poll, or the frame rate would count as delay.
        void Take(Message m, double arrived)
        {
            if (m.Type == Protocol.Ping)
            {
                Post(Protocol.Make(Protocol.Pong, w => w.WriteNumber("n", m.Int("n"))));
                clock.Pinged(m.Number("k"), m.Number("d"), arrived);
                if (m.Int("n") > 0) ping = (int)Math.Round(m.Number("d") * 2);
                return;
            }
            if (m.Type == Protocol.No && m.Yes("bye")) farewell = m.Text("say");
            inbox.Enqueue(m);
        }

        /// <summary>The next thing the server said. Seats and the state of the line are noted here on the way past.</summary>
        public bool Poll(out Message m)
        {
            if (!inbox.TryDequeue(out m)) return false;
            switch (m.Type)
            {
                case Protocol.Seat:
                    RoomId = m.Text("id");
                    Seat = m.Int("seat", -1);
                    Token = m.Text("token");
                    break;
                case Protocol.Link:
                    Delay = m.Int("d");
                    View = m.Int("view");
                    Slow = m.Yes("slow");
                    break;
                case Protocol.Left:
                    RoomId = Token = "";
                    Seat = -1;
                    break;
            }
            return true;
        }

        void Post(byte[] m) => outbox.Writer.TryWrite(m);

        // ---------------------------------------------------------------- what the player can ask for

        /// <summary>Opens a room and takes its first corner. No password: anyone can join.</summary>
        public void Create(string roomName, string password, RobotPlan robot) => Post(Protocol.Make(Protocol.Create, w =>
        {
            w.WriteString("name", roomName ?? "");
            w.WriteString("pass", password ?? "");
            Protocol.Write(w, "robot", robot);
        }));

        public void Join(string room, string password, RobotPlan robot) => Post(Protocol.Make(Protocol.Join, w =>
        {
            w.WriteString("id", room);
            w.WriteString("pass", password ?? "");
            Protocol.Write(w, "robot", robot);
        }));

        public void Watch(string room, string password) => Post(Protocol.Make(Protocol.Watch, w => { w.WriteString("id", room); w.WriteString("pass", password ?? ""); }));

        /// <summary>Back to a corner that was held, on a new NetClient, with the last one's RoomId and Token.</summary>
        public void Rejoin(string room, string token) => Post(Protocol.Make(Protocol.Rejoin, w => { w.WriteString("id", room); w.WriteString("token", token); }));

        public void UseRobot(RobotPlan robot) => Post(Protocol.Make(Protocol.Robot, w => Protocol.Write(w, "robot", robot)));
        public void Ready(bool on) => Post(Protocol.Make(Protocol.Ready, w => w.WriteBoolean("on", on)));
        public void Leave() => Post(Protocol.Make(Protocol.Leave));

        FighterInput sent = FighterInput.Nothing;
        double sentAt;

        /// <summary>
        /// The pilot's hands this frame. Only what's new goes out, plus a reminder now and then. Footwork is sent in steps of a
        /// tenth, so a trembling stick isn't sixty messages a second.
        /// </summary>
        public void Send(FighterInput now)
        {
            if (!ClockReady) return;
            now.X = (float)Math.Round(now.X, 1);
            now.Y = (float)Math.Round(now.Y, 1);
            double ms = Ms;
            if (now.Punch == FighterInput.NoPunch && now.Held == sent.Held && now.X == sent.X && now.Y == sent.Y && now.Ease0 == sent.Ease0 && now.Ease1 == sent.Ease1 && ms - sentAt < 250) return;
            sent = now;
            sentAt = ms;
            Post(Protocol.MakeInput((int)ServerTick, now));
        }

        public void Dispose()
        {
            stop.Cancel();
            outbox.Writer.TryComplete();
        }
    }
}
