using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text.Json;

namespace ScrapJockey
{
    /// <summary>
    /// What the game and the room server say to each other (RSB-T43), written and read in one place so that both ends are
    /// always built from the same words. Every message is one small JSON object whose "t" is its name; docs/online.md lists them.
    /// Times are in ticks of the server's clock, sixty a second.
    /// </summary>
    public static class Protocol
    {
        /// <summary>Goes up whenever the messages or the fight rules change: both ends must have the same.</summary>
        public const int Version = 1;
        public const int MostBytes = 4096;             // of any one message from a client
        public const int SnapshotEvery = 2;            // ticks: thirty a second
        public const int ObserverDelay = 60;           // ticks: everybody watching sees it a second late
        public const int NameLength = 18, RoomNameLength = 32, PasswordLength = 64, RobotNameLength = 12;
        public const float TicksPerMs = Fighter.Rate / 1000f;

        // From the game.
        public const string Hello = "hello", Create = "create", Join = "join", Watch = "watch", Rejoin = "rejoin", Robot = "robot",
                            Ready = "ready", Input = "in", Leave = "leave", Pong = "pong";
        // From the server.
        public const string Welcome = "welcome", No = "no", Lobby = "lobby", Seat = "seat", Room = "room", Link = "link", Start = "bout",
                            Snapshot = "s", Event = "e", Ping = "ping", Left = "left";

        // Why the answer was no.
        public const string Update = "update", Closed = "roomClosed", Full = "roomFull", WrongPassword = "wrongPassword", TooFast = "tooFast",
                            SeatGone = "seatGone", InRoom = "inRoom", AllTaken = "allTaken", BadRobot = "badRobot", Bad = "badMessage";

        public static string Say(string why)
        {
            switch (why)
            {
                case Update: return "Your game and the server are different versions. Update Scrap Jockey to play online.";
                case Closed: return "That room has closed.";
                case Full: return "Both corners are taken. You can still watch.";
                case WrongPassword: return "Wrong password.";
                case TooFast: return "Too fast. Wait a moment and try again.";
                case SeatGone: return "Your corner was given up.";
                case InRoom: return "You're already in a room.";
                case AllTaken: return "Every room is taken. Try again in a while.";
                case BadRobot: return "The server doesn't know that robot's parts.";
                default: return "The server didn't understand that.";
            }
        }

        public static byte[] Make(string t, Action<Utf8JsonWriter> rest = null)
        {
            var to = new ArrayBufferWriter<byte>(256);
            using (var w = new Utf8JsonWriter(to))
            {
                w.WriteStartObject();
                w.WriteString("t", t);
                rest?.Invoke(w);
                w.WriteEndObject();
            }
            return to.WrittenSpan.ToArray();
        }

        // ---------------------------------------------------------------- robots

        public static void Write(Utf8JsonWriter w, string field, RobotPlan plan)
        {
            w.WriteStartObject(field);
            w.WriteString("name", plan.name);
            w.WriteString("base", plan.@base);
            w.WriteStartArray("parts");
            if (plan.parts != null)
                foreach (SlotChoice c in plan.parts)
                {
                    if (c == null) continue;
                    w.WriteStartArray();
                    w.WriteStringValue(c.slot);
                    w.WriteStringValue(c.from ?? "");
                    w.WriteEndArray();
                }
            w.WriteEndArray();
            w.WriteEndObject();
        }

        /// <summary>
        /// A robot from somebody else's machine, or null if it isn't one. Only the names of parts are believed, and only names
        /// on the roster: what they're worth is worked out here (PartStats).
        /// </summary>
        public static RobotPlan ReadRobot(Message m, string field)
        {
            Message r = m.In(field);
            string home = r.Text("base");
            if (!PartStats.IsFighter(home)) return null;
            var plan = new RobotPlan { name = CleanName(r.Text("name"), RobotNameLength, "ROBOT").ToUpperInvariant(), @base = home.ToUpperInvariant() };
            var filled = new HashSet<string>();
            foreach (Message c in r.List("parts"))
            {
                string slot = c.TextAt(0), from = c.TextAt(1);
                if (!PartStats.IsSlot(slot) || !filled.Add(slot)) return null;
                // Bare is only for the face plate: an arm that isn't there can't punch.
                if (from == "" ? slot != PartStats.Plate : !PartStats.IsFighter(from)) return null;
                plan.parts.Add(new SlotChoice { slot = slot, from = from.ToUpperInvariant() });
            }
            return plan;
        }

        /// <summary>A name to put on other people's screens: printable, trimmed and not too long.</summary>
        public static string CleanName(string text, int most, string otherwise)
        {
            var keep = new System.Text.StringBuilder();
            foreach (char c in text ?? "")
                if (c >= ' ' && c != '<' && c != '>' && c != 127 && !char.IsSurrogate(c) && !char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)
                    keep.Append(c);
            string s = keep.ToString().Trim();
            if (s.Length > most) s = s.Substring(0, most).Trim();
            return s == "" ? otherwise : s;
        }

        // ---------------------------------------------------------------- a pilot's hands

        public static byte[] MakeInput(int stamp, FighterInput i) => Make(Input, w =>
        {
            w.WriteNumber("k", stamp);
            w.WriteNumber("h", (int)i.Held);
            if (i.X != 0f) w.WriteNumber("x", (int)Math.Round(i.X * 100f));
            if (i.Y != 0f) w.WriteNumber("y", (int)Math.Round(i.Y * 100f));
            if (i.Punch != FighterInput.NoPunch) w.WriteNumber("p", i.Punch);
            if (i.Ease0 != 0f) w.WriteNumber("e0", (int)Math.Round(i.Ease0 * 100f));
            if (i.Ease1 != 0f) w.WriteNumber("e1", (int)Math.Round(i.Ease1 * 100f));
        });

        public static FighterInput ReadInput(Message m) => new FighterInput
        {
            Held = (Held)m.Int("h"), X = m.Int("x") / 100f, Y = m.Int("y") / 100f, Punch = m.Int("p", FighterInput.NoPunch), Ease0 = m.Int("e0") / 100f, Ease1 = m.Int("e1") / 100f
        };

        // ---------------------------------------------------------------- the bout

        /// <summary>Where both fighters are. clock: ticks left in the round.</summary>
        public static byte[] MakeSnapshot(Bout b) => Make(Snapshot, w =>
        {
            w.WriteNumber("k", b.Tick);
            w.WriteNumber("p", (int)b.Phase);
            w.WriteNumber("c", (int)Math.Round(b.TimeLeft * Fighter.Rate));
            w.WriteNumber("r", b.Round);
            w.WriteStartArray("f");
            for (int s = 0; s < 2; s++)
            {
                w.WriteStartArray();
                foreach (int v in FighterView.Of(b, s).Numbers()) w.WriteNumberValue(v);
                w.WriteEndArray();
            }
            w.WriteEndArray();
        });

        /// <param name="viewer">Whose screen it's for: a seat, or -1 for everybody watching.</param>
        public static byte[] MakeEvent(BoutEvent e, int viewer) => Make(Event, w =>
        {
            w.WriteNumber("k", e.AtFor(viewer));
            w.WriteString("n", e.What.ToString());
            if (e.By >= 0) w.WriteNumber("w", e.By);
            if (e.Id != 0) w.WriteNumber("i", e.Id);
            switch (e.What)
            {
                case BoutNews.Throw:
                case BoutNews.Blow:
                    w.WriteNumber("s", e.Side);
                    w.WriteNumber("p", (int)e.Type);
                    if (e.Rush) w.WriteBoolean("rush", true);
                    if (e.What == BoutNews.Throw) { w.WriteNumber("l", e.AtFor(viewer) + e.Wind); break; }
                    w.WriteString("r", e.Result.ToString());
                    if (e.Damage > 0f) w.WriteNumber("d", (int)Math.Round(e.Damage * 10f));
                    if (e.Perfect) w.WriteBoolean("perfect", true);
                    if (e.Heavy) w.WriteBoolean("heavy", true);
                    if (e.Broke) w.WriteBoolean("broke", true);
                    break;
                case BoutNews.Phase:
                    w.WriteString("phase", e.Phase.ToString());
                    break;
            }
            if (e.Spot != Spot.None) w.WriteString("o", e.Spot.ToString());
            if (e.Beside != Spot.None) w.WriteString("o2", e.Beside.ToString());
            if (e.Until != 0) w.WriteNumber("u", e.Until);
            if (e.Chain != 0) w.WriteNumber("c", e.Chain);
            if (e.What == BoutNews.Phase || e.What == BoutNews.Count || e.What == BoutNews.Down || e.What == BoutNews.End) w.WriteNumber("v", e.Number);
            if (!string.IsNullOrEmpty(e.Text)) w.WriteString("say", e.Text);
        });

        /// <summary>An event as it was sent. All three of its clocks are the reader's own.</summary>
        public static BoutEvent ReadEvent(Message m)
        {
            int k = m.Int("k");
            return new BoutEvent
            {
                What = m.Name("n", BoutNews.Cover), By = m.Int("w", -1), Id = m.Int("i"), OnBy = k, OnOther = k, OnAll = k, Wind = Math.Max(0, m.Int("l", k) - k),
                Side = m.Int("s"), Type = (PunchType)m.Int("p"), Rush = m.Yes("rush"), Result = m.Name("r", PunchResult.Ignored), Damage = m.Int("d") / 10f,
                Perfect = m.Yes("perfect"), Heavy = m.Yes("heavy"), Broke = m.Yes("broke"), Phase = m.Name("phase", BoutPhase.Intro),
                Spot = m.Name("o", Spot.None), Beside = m.Name("o2", Spot.None), Until = m.Int("u"), Chain = m.Int("c"), Number = m.Int("v"), Text = m.Text("say")
            };
        }
    }

    /// <summary>A fighter in a snapshot: everything a screen needs to draw one.</summary>
    public struct FighterView
    {
        public float X, Z, Hp, Charge, Rush, Lean, Duck, Tall, Coil, Weight, Balance, Average, Rising;
        public bool High0, Low0, High1, Low1, Stunned, Helpless, Down, Rushing;
        public int Combo, Knockdowns;
        const int Count = 16;

        public static FighterView Of(Bout b, int seat)
        {
            Fighter f = b.Fighters[seat];
            return new FighterView
            {
                X = f.X, Z = f.Z, Hp = f.Hp, Charge = f.Charge.Fraction, Rush = f.Rush, Lean = f.Sway.Lean, Duck = f.Sway.DuckAmount, Tall = f.Sway.Tall,
                Coil = f.Stance.Coil, Weight = f.Stance.Weight, Balance = f.Feet.Balance, Average = f.Feet.Average, Rising = b.Rising(seat),
                High0 = f.High0, Low0 = f.Low0, High1 = f.High1, Low1 = f.Low1, Stunned = f.Now < f.StunUntil, Helpless = f.Helpless, Down = f.Down,
                Rushing = f.Rushing, Combo = f.Run.Count, Knockdowns = f.Knockdowns
            };
        }

        static int Percent(float v) => (int)Math.Round(v * 100f);

        // The order is the message: change it and Protocol.Version together.
        public int[] Numbers() => new[]
        {
            Percent(X), Percent(Z), (int)Math.Ceiling(Hp * 10f),
            (High0 ? 1 : 0) | (Low0 ? 2 : 0) | (High1 ? 4 : 0) | (Low1 ? 8 : 0) | (Stunned ? 16 : 0) | (Helpless ? 32 : 0) | (Down ? 64 : 0) | (Rushing ? 128 : 0),
            Percent(Charge), Percent(Rush), Percent(Lean), Percent(Duck), Percent(Tall), Percent(Coil), Percent(Weight), Percent(Balance), Percent(Average),
            Percent(Rising), Combo, Knockdowns
        };

        public static bool Read(Message m, out FighterView v)
        {
            v = default;
            var n = new int[Count];
            int i = 0;
            foreach (Message one in m.Items())
            {
                if (i == Count) break;
                n[i++] = one.Whole();
            }
            if (i < Count) return false;
            v = new FighterView
            {
                X = n[0] / 100f, Z = n[1] / 100f, Hp = n[2] / 10f, High0 = (n[3] & 1) != 0, Low0 = (n[3] & 2) != 0, High1 = (n[3] & 4) != 0, Low1 = (n[3] & 8) != 0,
                Stunned = (n[3] & 16) != 0, Helpless = (n[3] & 32) != 0, Down = (n[3] & 64) != 0, Rushing = (n[3] & 128) != 0,
                Charge = n[4] / 100f, Rush = n[5] / 100f, Lean = n[6] / 100f, Duck = n[7] / 100f, Tall = n[8] / 100f, Coil = n[9] / 100f, Weight = n[10] / 100f,
                Balance = n[11] / 100f, Average = n[12] / 100f, Rising = n[13] / 100f, Combo = n[14], Knockdowns = n[15]
            };
            return true;
        }
    }

    /// <summary>A message as it arrived. Anything missing or of the wrong kind reads as nothing, so a bad one can't throw.</summary>
    public readonly struct Message
    {
        readonly JsonElement at;
        Message(JsonElement e) => at = e;

        public static bool Read(ReadOnlyMemory<byte> bytes, out Message m)
        {
            m = default;
            try
            {
                using (JsonDocument d = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 }))
                {
                    if (d.RootElement.ValueKind != JsonValueKind.Object) return false;
                    m = new Message(d.RootElement.Clone());
                    return m.Type != "";
                }
            }
            catch (JsonException) { return false; }
        }

        public string Type => Text("t");

        bool Find(string field, out JsonElement e)
        {
            e = default;
            return at.ValueKind == JsonValueKind.Object && at.TryGetProperty(field, out e);
        }

        static string TextOf(JsonElement e)
        {
            if (e.ValueKind != JsonValueKind.String) return "";
            // Half of a surrogate pair is legal JSON and not legal text.
            try { return e.GetString() ?? ""; }
            catch (InvalidOperationException) { return ""; }
        }

        public string Text(string field) => Find(field, out JsonElement e) ? TextOf(e) : "";
        public bool Yes(string field) => Find(field, out JsonElement e) && e.ValueKind == JsonValueKind.True;
        public int Int(string field, int otherwise = 0) => Find(field, out JsonElement e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out int v) ? v : otherwise;
        public double Number(string field) => Find(field, out JsonElement e) && e.ValueKind == JsonValueKind.Number && e.TryGetDouble(out double v) ? v : 0;
        public int Whole() => at.ValueKind == JsonValueKind.Number && at.TryGetInt32(out int v) ? v : 0;
        public string AsText() => TextOf(at);
        public bool Any => at.ValueKind != JsonValueKind.Undefined && at.ValueKind != JsonValueKind.Null;
        public Message In(string field) => Find(field, out JsonElement e) ? new Message(e) : default;
        public T Name<T>(string field, T otherwise) where T : struct => Enum.TryParse(Text(field), out T v) ? v : otherwise;
        public Message[] List(string field) => In(field).Items();

        public Message[] Items()
        {
            if (at.ValueKind != JsonValueKind.Array) return Array.Empty<Message>();
            var all = new Message[at.GetArrayLength()];
            for (int i = 0; i < all.Length; i++) all[i] = new Message(at[i]);
            return all;
        }

        public string TextAt(int i) => at.ValueKind == JsonValueKind.Array && at.GetArrayLength() > i ? TextOf(at[i]) : "";
    }
}
