using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// VS over the internet (RSB-T44): the line to the room server, the lobby, a room and its robots, and the bout. Game ticks it
    /// in Mode.Online and goes back to the title when it says so. The pages are drawn in OnlinePages.cs, the letters in
    /// OnlineTyping.cs, and the bout is OnlineBout.cs.
    /// Command line: -server URL; -online opens on the lobby, and "-online host", "join" or "watch" goes on by itself, for
    /// checking, with -autoplay getting ready and boxing too; -player NAME is who to be and -bring FIGHTER the robot to bring.
    /// None of those save anything.
    /// </summary>
    [DefaultExecutionOrder(-50)]      // reads its flags before Game asks
    public sealed partial class OnlineMode : MonoBehaviour
    {
        public static OnlineMode I { get; private set; }
        /// <summary>Started from the command line, straight into the lobby.</summary>
        public static bool Flagged { get; private set; }

        enum Page { Name, Waiting, Lost, Lobby, Choice, Host, Number, Password, Room, Robots, Bout }

        sealed class Listed
        {
            public string Id = "", Name = "", Owner = "";
            public bool Locked, Fighting;
            public int Watching;
            public readonly List<string> People = new List<string>();
            public string Title => Name != "" ? Name : Owner + "'S ROOM";
        }

        sealed class Corner
        {
            public string Name = "";
            public bool Ready, Away;
            public int Ping = -1;
            public RobotPlan Robot;
            public RobotStats Stats = RobotStats.Even;
        }

        sealed class RoomInfo
        {
            public string Id = "", Name = "", Owner = "", Last = "";
            public bool Locked, Fighting;
            public int Watching;
            public readonly Corner[] Corners = new Corner[2];
            public string Title => Name != "" ? Name : Owner + "'S ROOM";
        }

        const string NameKey = "scrapjockey.online.name";

        NetClient net;
        Page page;
        readonly List<Listed> rooms = new List<Listed>();
        RoomInfo room;
        OnlineBout bout;
        RobotPair pair;
        string lost = "", note = "", player = "";
        float noteUntil, since;
        bool leaving, leaveMenu, welcomed;
        // The room being asked for.
        Listed wanted;
        string wantedId = "";
        bool wantWatch;

        // Getting a held corner back after the line drops (RSB-T58).
        string backRoom = "", backToken = "";
        float backUntil, backNext;
        const float BackFor = Bout.HeldAtOnce, BackEvery = 1.5f;

        // From the command line.
        string auto = "", bring;
        bool nameGiven, autoAsked;

        /// <summary>Letters are going into a box, so the game's own keys mean nothing.</summary>
        public bool Typing => typing != null;
        /// <summary>A bout is on the screen.</summary>
        public bool Boxing => page == Page.Bout && bout != null;
        /// <summary>This player is in it, looking out of a robot's head.</summary>
        public bool InRing => Boxing && !bout.Watching;
        /// <summary>A robot in the bout on screen, by its corner; null for the pilot's own.</summary>
        public Opponent Robot(int corner) => bout?.Rig(corner);
        int Seat => net != null ? net.Seat : -1;
        RobotPlan mine;

        void Awake()
        {
            I = this;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length && !args[i + 1].StartsWith("-") ? args[i + 1] : "";
                if (args[i] == "-online") { Flagged = true; auto = next; }
                if (args[i] == "-player" && next != "") { player = Protocol.CleanName(next, Protocol.NameLength, ""); nameGiven = player != ""; }
                if (args[i] == "-bring") bring = next.ToUpperInvariant();
            }
            pair = gameObject.AddComponent<RobotPair>();
        }

        // ---------------------------------------------------------------- in and out

        public void Open()
        {
            leaving = false;
            note = "";
            mine = PartStats.IsFighter(bring) ? new RobotPlan { name = bring, @base = bring } : Garage.Robot;
            if (!nameGiven) player = PlayerPrefs.GetString(NameKey, "");
            if (ServerAddress.Url == "") { Lose("ONLINE PLAY ISN'T SET UP IN THIS COPY OF THE GAME."); return; }
            if (player == "") { Go(Page.Name); Edit(nameField, ""); return; }
            Connect();
        }

        public void Close()
        {
            StopTyping();
            EndBout();
            pair.Hide();
            backRoom = backToken = "";
            HangUp();
            room = null;
            rooms.Clear();
        }

        void OnDestroy() => HangUp();

        void HangUp()
        {
            if (net == null) return;
            net.Dispose();
            net = null;
        }

        void Connect()
        {
            HangUp();
            welcomed = false;
            rooms.Clear();
            net = new NetClient();
            net.Connect(ServerAddress.Url, player);
            bout?.Use(net);
            if (backToken == "") Go(Page.Waiting);
        }

        void Lose(string why)
        {
            HangUp();
            EndBout();
            room = null;
            lost = why.ToUpperInvariant();
            Go(Page.Lost);
        }

        void Go(Page p)
        {
            if (page != p) { pick = 0; SoundPage.Close(); BindsPage.Close(); }
            page = p;
            clicked = -1;
            since = 0f;
            leaveMenu = false;
            if (p != Page.Room && p != Page.Robots) pair.Hide();
            BuildRows();
        }

        void Say(string what)
        {
            note = what.ToUpperInvariant();
            noteUntil = Time.unscaledTime + 5f;
        }

        // ---------------------------------------------------------------- per frame

        /// <summary>True when it's over and the title is wanted.</summary>
        public bool Tick(GameInput gi)
        {
            since += Time.unscaledDeltaTime;
            while (net != null && net.Poll(out Message m)) Hear(m);
            if (net != null && net.State == NetClient.Line.Closed) Dropped();
            if (backToken != "" && net == null) ComeBack();
            Automatic();
            if (page == Page.Bout && bout != null)
            {
                bout.Tick(leaveMenu);
                if (bout.Finished && (room == null || !room.Fighting)) { EndBout(); Go(Page.Room); }
            }
            if (typing != null) TypingTick();
            else Navigate(gi);
            return leaving;
        }

        void Dropped()
        {
            string why = net.Problem, token = net.Token, id = net.RoomId;
            HangUp();
            if (backToken == "" && token != "" && room != null)
            {
                // The corner is held for a while: go straight back for it.
                backRoom = id;
                backToken = token;
                backUntil = Time.unscaledTime + (Boxing ? BackFor : 60f);
                backNext = Time.unscaledTime + 0.3f;
                return;
            }
            if (backToken != "") { backNext = Time.unscaledTime + BackEvery; return; }
            Lose(why == "" ? "The line to the server dropped." : why);
        }

        void ComeBack()
        {
            if (Time.unscaledTime > backUntil)
            {
                backRoom = backToken = "";
                Lose("The line to the server dropped, and it took too long to come back.");
            }
            else if (Time.unscaledTime >= backNext) Connect();
        }

        /// <summary>Seconds left to get the corner back, or -1 when the line is up.</summary>
        int BackIn => backToken == "" ? -1 : Mathf.Max(0, Mathf.CeilToInt(backUntil - Time.unscaledTime));

        void Hear(Message m)
        {
            switch (m.Type)
            {
                case Protocol.Welcome:
                    welcomed = true;
                    player = m.Text("name");
                    if (backToken != "") net.Rejoin(backRoom, backToken);
                    else if (page == Page.Waiting) Go(Page.Lobby);
                    break;
                case Protocol.Lobby: HearLobby(m); break;
                case Protocol.No: Refused(m); break;
                case Protocol.Seat:
                    backRoom = backToken = "";
                    StopTyping();
                    noteUntil = 0f;
                    if (bout == null) Go(Page.Room);
                    break;
                case Protocol.Room: HearRoom(m); break;
                case Protocol.Start:
                    EndBout();
                    BeginBout();
                    break;
                case Protocol.Snapshot:
                    // Somebody who comes in halfway never heard the bell.
                    if (bout == null && room != null && room.Fighting) BeginBout();
                    bout?.Snapshot(m);
                    break;
                case Protocol.Event: bout?.Event(m); break;
                case Protocol.Left:
                    string why = m.Text("why");
                    EndBout();
                    room = null;
                    if (why == Protocol.Closed) Say("THE ROOM HAS CLOSED.");
                    else if (why == "elsewhere") Say("YOUR CORNER WAS TAKEN OVER BY ANOTHER COPY OF THE GAME.");
                    Go(Page.Lobby);
                    break;
            }
        }

        void Refused(Message m)
        {
            if (m.Yes("bye")) return;             // the line is about to close, and says why
            string why = m.Text("why");
            if (why == Protocol.SeatGone)
            {
                backRoom = backToken = "";
                EndBout();
                room = null;
                Say(Protocol.Say(why));
                Go(Page.Lobby);
                return;
            }
            Say(Protocol.Say(why));
            if (why == Protocol.WrongPassword) { Go(Page.Password); Edit(passField, ""); }
            else if (why == Protocol.Closed && page != Page.Lobby) Go(Page.Lobby);
            AudioHub.I.Play(Sfx.Armor, 0.6f);
        }

        void HearLobby(Message m)
        {
            string on = PickedRoom?.Id;
            rooms.Clear();
            foreach (Message r in m.List("rooms"))
            {
                var l = new Listed
                {
                    Id = r.Text("id"), Name = r.Text("name").ToUpperInvariant(), Owner = r.Text("owner").ToUpperInvariant(), Locked = r.Yes("locked"),
                    Fighting = r.Yes("fighting"), Watching = r.Int("watching")
                };
                foreach (Message p in r.List("people")) l.People.Add(p.AsText().ToUpperInvariant());
                rooms.Add(l);
            }
            // The ones with a corner free come first.
            rooms.Sort((a, b) => a.People.Count != b.People.Count ? a.People.Count.CompareTo(b.People.Count) : string.CompareOrdinal(a.Id, b.Id));
            if (page != Page.Lobby) return;
            BuildRows();
            int at = on == null ? -1 : rows.FindIndex(r => r.Room != null && r.Room.Id == on);
            if (at >= 0) pick = at;
        }

        void HearRoom(Message m)
        {
            var r = new RoomInfo
            {
                Id = m.Text("id"), Name = m.Text("name").ToUpperInvariant(), Owner = m.Text("owner").ToUpperInvariant(), Last = m.Text("last").ToUpperInvariant(),
                Locked = m.Yes("locked"), Fighting = m.Yes("fighting"), Watching = m.Int("watching")
            };
            Message[] corners = m.List("corners");
            for (int s = 0; s < 2 && s < corners.Length; s++)
            {
                if (!corners[s].Any) continue;
                RobotPlan plan = Protocol.ReadRobot(corners[s], "robot");
                r.Corners[s] = new Corner
                {
                    Name = corners[s].Text("name").ToUpperInvariant(), Ready = corners[s].Yes("ready"), Away = corners[s].Yes("away"),
                    Ping = corners[s].Int("ping", -1), Robot = plan, Stats = plan != null ? PartStats.Of(plan) : RobotStats.Even
                };
            }
            for (int s = 0; s < 2; s++)
            {
                if (room == null || room.Id != r.Id) break;
                if (room.Corners[s] == null && r.Corners[s] != null) { AudioHub.I.Play(Sfx.Bell, 0.5f); Say(r.Corners[s].Name + " IS IN THE CORNER"); }
                else if (room.Corners[s] != null && r.Corners[s] == null) { AudioHub.I.Play(Sfx.Back); Say(room.Corners[s].Name + " HAS LEFT"); }
                else if (r.Corners[s] != null && r.Corners[s].Ready && !room.Corners[s].Ready) AudioHub.I.Play(Sfx.Ready, 0.7f);
            }
            room = r;
            if (page == Page.Room) BuildRows();
        }

        // ---------------------------------------------------------------- the bout

        void BeginBout()
        {
            if (room == null || room.Corners[0]?.Robot == null || room.Corners[1]?.Robot == null) return;
            StopTyping();
            Go(Page.Bout);
            pair.Hide();
            bout = new OnlineBout(net, room.Corners[0].Robot, room.Corners[1].Robot, room.Corners[0].Name, room.Corners[1].Name, Seat);
        }

        void EndBout()
        {
            if (bout == null) return;
            bout.Close();
            bout = null;
        }

        // ---------------------------------------------------------------- what can be asked for

        void Host()
        {
            net.Create(hostField.Text, hostPass.Text, mine);
        }

        void Ask(string id, bool watch, string password)
        {
            wantedId = id;
            wantWatch = watch;
            if (watch) net.Watch(id, password);
            else net.Join(id, password, mine);
        }

        void AskFor(Listed r, bool watch)
        {
            wanted = r;
            wantedId = r.Id;
            wantWatch = watch;
            if (r.Locked) { Go(Page.Password); Edit(passField, ""); }
            else Ask(r.Id, watch, "");
        }

        void Automatic()
        {
            if (net == null || !welcomed || net.State != NetClient.Line.Open) return;
            if (page == Page.Lobby && !autoAsked && auto != "" && since > 0.5f)
            {
                if (auto == "host") { autoAsked = true; Host(); }
                else
                {
                    Listed r = rooms.Find(x => !x.Locked && (auto == "watch" ? x.People.Count > 0 : x.People.Count == 1));
                    if (r != null) { autoAsked = true; AskFor(r, auto == "watch"); }
                }
            }
            if (page == Page.Room && Game.I.Autoplays && Seat >= 0 && room != null && since > 4f && room.Corners[1 - Seat] != null && room.Corners[Seat] != null && !room.Corners[Seat].Ready)
            {
                since = 0f;
                net.Ready(true);
            }
        }
    }
}
