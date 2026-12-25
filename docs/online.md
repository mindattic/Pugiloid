# Playing online

Two people box each other with the robots they've built, and others can watch. A small server keeps the rooms and referees every bout.
The game only sends what a player's hands are doing; the server decides everything else.

## Play

1. Choose **ONLINE VS** on the title. The first time, it asks what to call you.
2. **OPEN A ROOM**, with a name and a password if you like, and tell somebody its number. Or pick a room from the list, or **JOIN BY NUMBER**.
3. In the room both robots stand side by side with their stats. **CHANGE ROBOT** offers your own, the opponents you've designed and the ten on the circuit.
4. When both fighters choose **READY** the bout starts. Afterwards you're back in the room, and **REMATCH** goes again.

Anybody else can **WATCH** from ringside. Left and right switch to either fighter's own view.

Escape opens a menu in a bout, but the bout goes on behind it. If your line drops the game calls back by itself for 20 seconds.

The game finds its server in `server.txt` beside the exe, which the build writes from `tools/hosting/hosting.local.json`. Without either, ONLINE VS says it isn't set up.
`-server ws://127.0.0.1:3061/ws` uses another one. For checking: `-online host`, `join` or `watch` goes straight into a room, `-player NAME` and `-bring FIGHTER` say who
and with what, and `-autoplay` lets the bot get ready and box.

## Rooms

- Opening a room gives it a three-digit number and puts you in its first corner. A name and a password are optional.
- Rooms are listed for everybody. One with a password is marked locked.
- The second person takes the other corner. Up to 20 more can watch.
- The bout starts when both fighters are ready. Changing robots makes both ready up again. After a bout the room stays open for a rematch.
- If a fighter's connection drops, the bout stops and waits: up to 20 seconds at a time and 60 seconds over the whole bout, then it's a forfeit.
  Punches already on their way still land. Before a bout, a corner is kept for 60 seconds.
- Leaving on purpose gives up the corner, and the bout.
- The countdown on screen is the 20 seconds; how much of the 60 is left isn't shown.
- A room closes when both corners have been left, or when nobody has been in them for a minute.
- People watching see everything a second late, so nobody can use them as a second pair of eyes.

## The same rules for both

Both fighters have the same punches, guards, leans, rolls, footwork, charge, combinations, openings and rush. Only the parts on their robots
differ. The server works out what those parts are worth itself, and every stat is held between 75 and 135. Nothing is random.

It's the single-player boxing with these differences:

- A punch has a wind-up long enough to see and answer: 0.38 s for a jab, 0.42 a cross, 0.45 a hook, 0.48 an uppercut, and a little less on a fast robot.
- A blocked punch always leaves its thrower open, even in the middle of a combination.
- An uppercut goes to the body: block it low or lean away. Ducking into one hurts half as much again.
- Three one-minute rounds. Press the punches quickly to get up. Three knockdowns end it, and otherwise the points decide.

## Fair on any connection

You always get the punch's whole wind-up to answer it, however slow your line is. When a punch is thrown, the server tells your game when it will land
on *your* screen, allowing for the time the news takes to reach you. Your guard is judged as it was at that moment by your clock. The server
waits for your messages from then to arrive before it decides.

- It makes up for up to 100 ms each way (a ping of 200). Past that the game is told the line is slow, and the rest of the delay is the player's.
- Times in messages are held to what the measured line makes possible, so a game can't claim to have blocked earlier than it could have.
- The result of a punch is known a moment after it lands: about a tenth of a second on good lines and up to about 0.4 s on two very slow ones.

**What it can't stop.** Someone with an altered game can make a fast line look slow and get more time to react. The server spots it when their answers keep
arriving sooner than a line that slow could bring them, and allows them less. That limits the gain but doesn't remove it. Each fighter's ping is shown in the room.
A program that blocks for its player can't be told from a very good player.

## Run it here

```
dotnet run --project Server/ScrapFighter.Server
```

It listens on `ws://127.0.0.1:3061/ws`. `HOST` and `PORT` change that. `http://127.0.0.1:3061/healthz` says how many people and rooms there are.

The bots start a server of their own:

```
dotnet run -c Release --project Server/ScrapFighter.Server.Bots -- bout      a whole bout in real time, watched, with a dropped line
dotnet run -c Release --project Server/ScrapFighter.Server.Bots -- spar      opens a room on 127.0.0.1:3061 and boxes the first person to join it
dotnet run -c Release --project Server/ScrapFighter.Server.Bots -- checks    passwords, versions, nonsense, limits, leaving
dotnet run -c Release --project Server/ScrapFighter.Server.Bots -- fair      block and dodge rates at different pings
dotnet run -c Release --project Server/ScrapFighter.Server.Bots -- live      the same over real sockets
dotnet run -c Release --project Server/ScrapFighter.Server.Bots -- fake      what faking a slow line gains
```

`bout` takes `--ping`, `--ping2`, `--jitter` (ms) and `--loss` (0.01 is 1%).

## Put it on a server

It needs an x86-64 Linux box with systemd and Caddy, and a host name that points to it.

1. Copy `tools/hosting/hosting.json` to `tools/hosting/hosting.local.json` and put the real address, login and key file in it. Git ignores that file; this repo is public.
2. `.\tools\deploy-server.ps1 -BuildOnly` builds and packs it without connecting to anything.
3. `.\tools\deploy-server.ps1` installs or updates it, and checks it answers.

The server is one file with its own .NET inside. It lives in `/opt/scrapfighter`, runs as `scrapfighter.service` on 127.0.0.1:3061, and has its own block in the
Caddyfile. One previous copy is kept, and comes back by itself if a new one doesn't start. An update ends any bout in progress.

**Versions.** `Protocol.Version` goes up whenever the messages or the fight rules change. A game with another version is told to update. Put the new server up when the new game goes out.

## Messages

Each is a small JSON object over one WebSocket, and `t` is its name. Times are in ticks of the server's clock, 60 a second. The code is
`Assets/Scripts/Rules/Protocol.cs`; the game uses it through `Assets/Scripts/Net/NetClient.cs`.

From the game:

| `t` | What | Fields |
| --- | --- | --- |
| `hello` | First of all | `v` version, `name` |
| `create` | Open a room | `name`, `pass`, `robot` |
| `join` | Take the free corner | `id`, `pass`, `robot` |
| `watch` | Watch | `id`, `pass` |
| `rejoin` | Back to a held corner | `id`, `token` |
| `robot` | Change robot, before a bout | `robot` |
| `ready` | Ready, or not | `on` |
| `in` | The pilot's hands | `k` when, `h` what's held (`Held`), `x` `y` footwork in percent, `p` a punch pressed, 0 to 5 |
| `leave` | Leave the room | |
| `pong` | Answers a ping | `n` |

A `robot` is `name`, `base` and `parts`, a list of `[slot, fighter]`.

From the server:

| `t` | What | Fields |
| --- | --- | --- |
| `welcome` | You're in | `v`, `name` |
| `no` | Refused | `why`, `say` in words for the player, `bye` if the line closes too |
| `lobby` | The rooms, whenever they change | `rooms`: `id` `name` `owner` `locked` `fighting` `watching` `people` |
| `seat` | Your place | `id`, `seat` 0 or 1, or -1 watching, `token` to come back with |
| `room` | The room, whenever it changes | as in `lobby`, `last` result, `corners`: `name` `ready` `away` `ping` `robot` |
| `link` | Your line as measured | `d` delay, `view` how far behind to draw, `slow` |
| `bout` | A bout begins | `k` |
| `s` | Both fighters, 30 times a second | `k`, `p` phase, `c` ticks left, `r` round, `f` two lists of numbers (`FighterView`) |
| `e` | Something happened | `k` when, on your screen, `n` which: see below |
| `ping` | Sets the clock | `n`, `k` ms, `d` ms one way |
| `left` | Out of the room | `why`: `left`, `roomClosed`, `elsewhere` |

`why` is one of `update`, `roomClosed`, `roomFull`, `wrongPassword`, `tooFast`, `seatGone`, `inRoom`, `allTaken`, `badRobot`, `badMessage`.

Events (`w` is the corner it's about):

| `n` | What | Fields |
| --- | --- | --- |
| `Throw` | A wind-up starts | `i` id, `s` hand, `p` punch, `l` when it lands on your screen, `rush` |
| `Blow` | What it came to | `i` `s` `p`, `r` Hit, Counter, Opening, Blocked, Missed or Short, `d` damage x 10, `perfect` `heavy` `broke`, `o` the gap it hit, `c` chain, `say` |
| `Cut` | A wind-up was knocked away | `i` |
| `Open`, `Cover` | A fighter is open, or covers up | `o` where, from the other one's hands, `u` until, `c` chain |
| `RushReady` | The rush meter is full | |
| `Phase` | Intro, Ready, Fight, Down, RoundEnd, Held, Result | `phase`, `v` round, `u` until |
| `Down`, `Count`, `Up` | Knockdowns | `v` how many, or the count |
| `End` | It's over | `v` the winner's corner, or -1, `say` how |

## Limits

4 KB a message, about 90 messages a second, 12 connections an address, 200 rooms, 20 watching a room. A line that says nothing for 5 seconds is dropped. A wrong password
makes a room wait a second before the next try. Web pages can't connect.
