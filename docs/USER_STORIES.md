---
codex: 1
project: ScrapJockey.Game
code: RSB
layer: stories
status: living
updated: 2026-12-16
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# ScrapJockey.Game — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| RSB-T1 | 2026-12-16 | docs | closed | Start the permanent ticket log in the ticket database | — |
| RSB-T2 | 2026-12-16 | feature | closed | ServoBout: an original Unity 7 first-person robot-boxing game built from servobout.md - opponents assembled from separate parts, two independent fists, guards, dodges, charged rush punches, red-on-black 4-shade look with scanlines, synth sound, rounds, 10-count knockdowns, a tournament, a batch Windows build | 7f3f41c |
| RSB-T3 | 2026-12-16 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T4 | 2026-12-16 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T5 | 2026-12-17 | fix | closed | Bughunt: sweep the ServoBout source for real defects and fix each one | bughunt: pause/hit-stop input gating, per-bout AI timer reset, scanline texture leak |
| RSB-T6 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T7 | 2026-12-17 | feature | closed | Intake works as one: wire its features together and prove the epic's acceptance end to end | e4bca3c |
| RSB-T8 | 2026-12-17 | fix | closed | Bughunt (second pass): sweep the ServoBout source for real defects and fix each one | ServoBout -shots self-test (17/17) |
| RSB-T9 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T10 | 2026-12-17 | feature | closed | Boxer control scheme and stance-driven punching: six real punches (jab, cross, lead/rear hook, lead/rear body uppercut), triggers block, L1/R1 lean and roll under; power comes from stance (coil and weight) so punch order matters - jab loads the cross, the cross loads the left hook, the hook loads a twisting cross, a roll loads a full hook. Classic scheme kept on the same model. | ServoBout -shots self-test (17/17) |
| RSB-T11 | 2026-12-18 | feature | closed | Boxers drawn as layered sprites in 3D space: every robot part and the pilot's fists, arms and chest are flat sprites baked into per-part sprite sheets (16 turn x 5 tilt frames) so twists, hooks and punches toward the camera read as sprite frames, each part independent and readable | ServoBout -shots self-test (17/17, shots4) |
| RSB-T12 | 2026-12-18 | feature | closed | Intake works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T13 | 2026-12-18 | feature | closed | ServoBout: drop the Classic pad scheme (Boxer only), polish the segmented sprite boxers, and export a picture of each boxer and its move set to Assets/Boxers | ServoBout -gallery (6 boxer sheets) + -shots self-test (17/17) |
| RSB-T14 | 2026-12-18 | fix | closed | ServoBout bughunt: a cracked face plate stayed parented to the robot and slid round the ring after it as it stalked; its spark burst was offset in world space, off the face once the robot turned | ServoBout -shots self-test (17/17) |
| RSB-T15 | 2026-12-18 | feature | closed | Tour flag (--tour): a self-playing filmable showcase driven by the game's own bot through the player input path, looping modes and levels, high scores kept out of the real table, any key quits; run.ps1 Tour override; sounds for every player-facing event that lacked one | 838d579 |
| RSB-T16 | 2026-12-22 | feature | closed | ServoBout plays, teaches and presents itself like a professional boxing game | children done |
| RSB-T17 | 2026-12-22 | feature | closed | Every punch from both hands on buttons or sticks, with combo power set by balance | children done |
| RSB-T18 | 2026-12-22 | feature | closed | Balance from the average of foot turning scales combo power; jab, cross, hooks and uppercuts on D-pad+buttons or flicked on both analog sticks; input buffer, named combinations, feet and balance HUD, rumble | staged |
| RSB-T19 | 2026-12-22 | feature | closed | A gym mode that teaches each punch, the foot turn, balance and named combinations against a robot that does not hit back until the last lessons; bout stats for balance and best combo | staged |
| RSB-T20 | 2026-12-22 | feature | closed | Balance-driven combinations works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T21 | 2026-12-22 | feature | closed | The boxers and the pilot's arms look like sleek, purpose-built fighting machines, not assembled junk | children done |
| RSB-T22 | 2026-12-22 | feature | closed | Redraw all six robots and the pilot's gauntlets, arms and chest as sleek angular armour with tapered limbs; new taglines; no found objects | staged |
| RSB-T23 | 2026-12-22 | feature | closed | Robot Studio: an Electron app that shows every part of a robot and lets the owner swap and reassemble them, saved for the game to use | children done |
| RSB-T24 | 2026-12-22 | feature | closed | Every body part is its own piece in the game and the Studio: head, neck, upper torso, lower torso, shoulders, biceps, triceps, fists, pelvis, thighs, knees, ankles, feet (plus forearms and shins), with shared posing and part-swapping code | staged |
| RSB-T25 | 2026-12-22 | feature | closed | Robot Studio Electron app: 3D view of a robot assembled or exploded, a slot list, swap/remove/restore any part, save and load robots, fight one in the game | staged |
| RSB-T26 | 2026-12-22 | feature | closed | The pilot's own fists still look silly: drop the chest, and give the pilot detailed gauntlets (separate fingers, knuckles, thumb, wrist joint, sculpted forearm) held in a real boxing guard | staged |
| RSB-T27 | 2026-12-22 | feature | closed | Defence opens a weak spot, the right punch into it opens the next: block or dodge, read the opening, chain the counters | staged |
| RSB-T28 | 2026-12-22 | feature | closed | Sleek robot fighters works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T29 | 2026-12-22 | fix | closed | The built-in bot never throws the cross in the gym since it stopped swinging cold; -gym takes a lesson number to start at | staged |
| RSB-T30 | 2026-12-22 | feature | closed | Leaning and rolling under turn the feet and take a place in named combinations; the owner's sequence (jab, cross, slip right, roll under, left hook, right hook, jab, jab, right uppercut) is a named combination | staged |
| RSB-T31 | 2026-12-22 | fix | closed | The right leg turns inward and the feet look deformed; both legs should stand naturally in a boxing stance, in the game and the Studio | staged |
| RSB-T32 | 2026-12-22 | chore | closed | Owner: rename repo and game to Pugiloid, not Retro.ServoBout; it is its own unique game, only borrowing the aesthetic from Teleroboxer. Folder, GitHub repo, exe, window titles, namespaces, docs, site and tour entries | 0d4a3ac |
| RSB-T33 | 2026-12-22 | feature | closed | The Robot Studio inside the game: beat a robot, win parts, build your own player robot whose stats come from its parts | children done |
| RSB-T34 | 2026-12-22 | feature | closed | Each part changes power, speed, armour, reach or balance; beating a robot wins some of its parts, kept in the save | 09ae980 |
| RSB-T35 | 2026-12-22 | feature | closed | In-game build screen for pad and keyboard: see the robot, swap owned parts, see the stats change, fight with it | 09ae980 |
| RSB-T36 | 2026-12-22 | feature | closed | More enemies, each with its own moveset, preferences, special attack and personal quirk, as in Punch-Out | children done |
| RSB-T37 | 2026-12-22 | feature | closed | Each robot has its own moveset, preferences, a telegraphed special attack and a quirk that can be exploited | 09ae980 |
| RSB-T38 | 2026-12-22 | feature | closed | More robots with their own original look, moveset, special and quirk | 09ae980 |
| RSB-T39 | 2026-12-22 | feature | closed | A shared charge every fighter spends on punches and wins back by defending, balance and rest, so nobody can punch their way to victory; the same rule for the player, the robots and an online opponent | 646ca47 |
| RSB-T40 | 2026-12-22 | feature | closed | Hits flicker the reception; the more punch drunk the pilot is, the more the cel shading wears off and the picture turns to 16-bit pixels | 646ca47 |
| RSB-T41 | 2026-12-22 | feature | closed | Two players join a room and box each other over the internet, others watch; a hub-and-spoke server on Hetzner like the OneThousandMiles one keeps it fair; every fighter follows the same rules | children done |
| RSB-T42 | 2026-12-22 | feature | closed | The fight rules as plain C# without Unity, driving player, robot and online opponent alike, so the server can run them | e692540 |
| RSB-T43 | 2026-12-22 | feature | closed | Rooms, codes, two fighters plus observers, authoritative bout, deployed beside the OneThousandMiles server | 92ba363 |
| RSB-T44 | 2026-12-22 | feature | closed | Host, join, watch; the bout played over the network | 62d5094 |
| RSB-T45 | 2026-12-22 | feature | closed | Robot Studio works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T46 | 2026-12-23 | feature | closed | Owner: combine the Studio into the game so you can build your own player and design new opponents. The workshop also makes opponents: parts, name, moveset, special, quirk and temperament; saved, fought from the menu, and later usable by the Studio's robot files | 938a237c9e581802a9174454d1d3a78948f5ade8 |
| RSB-T47 | 2026-12-23 | feature | closed | Owner: create a new Prose universe with story, scenarios and characters, and put everything into the game so it feels high quality, AAA. Robots built from scrap settle disagreements without bloodshed on a generation ship on its sublight journey to Tau Ceti; a colony already exists there; they are six years from arriving, so this peacekeeping has gone on for over a generation | children done |
| RSB-T48 | 2026-12-23 | feature | closed | World, history, factions, characters, scenarios and the story of the season, written in Prose's own format | bc1bcc1 |
| RSB-T49 | 2026-12-23 | feature | closed | Story campaign: each bout settles a dispute between people aboard; scenes before and after bouts, characters, choices of case, an ending; presentation to match | bc1bcc1 |
| RSB-T50 | 2026-12-23 | feature | closed | More fighters, each with a personality works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T51 | 2026-12-23 | feature | closed | Owner: Pugiloid is a terrible name; call it ScrapFighter. Game, repo, namespaces, exe, save folder and registry key (carry old saves over), Studio, server, docs, Prose universe; the machines in the story are scrapfighters. Do it after the designer, server and story work has landed | 4e4491c |
| RSB-T52 | 2026-12-23 | feature | closed | Build your own robot from parts you win works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T53 | 2026-12-23 | feature | closed | A story world for Pugiloid: scrap robots keep the peace on a generation ship works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T54 | 2026-12-23 | feature | closed | Add -press "2:down 2.5:enter 6:w" and use it to check the workshop's opponent editor (new, rename, save, fight, back). WorkshopScreen reads Keyboard.current and onTextInput directly, so queue real key and text events on an Input System keyboard rather than setting GameInput's properties. Session saves nothing (the saves flag and OnRecord in Game.Awake); check keys still arrive with the window unfocused. | ac553725d2b98ee76f87aecf4d57b35ae37cfffc |
| RSB-T55 | 2026-12-23 | feature | closed | ONLINE VS after STORY; lobby, letter picker, room with both robots turning, ready, change robot, rematch, plain refusals, TRY AGAIN, version mismatch. BuildScript writes server.txt from hosting.local.json (never commit the address); -server overrides; neither means not set up. New OnlineMode hooked in like StoryMode; -online host\|join\|watch. Title fits: 10 items at size 20 from y 272 end at 632. Lobby has no ping of its own: expose twice the "d" of each ping from NetClient.Take. Read a corner's robot with Protocol.ReadRobot(corner, "robot"). WorkshopScreen's stand code is private and holds one robot, so share or copy it. | 4d8aaa6 |
| RSB-T56 | 2026-12-23 | feature | closed | Draw a fighter's bout only from snapshots and events; -autoplay uses a simple brain through NetHands. PlayerRig.Update and Opponent.Think decide damage, so they need a driven mode that skips Bot, Queue, Resolve, Think, Stalk and Match. Rules marks are z -1.35 and +1.35 in a ring of 2.6 each way; seat 1 needs turning 180 degrees. Events name the thrower's own hand: the other robot's Attack.Side is 1 - Side; an uppercut is AttackKind.Body; Open spots are already the hitter's hands. Wind-up is Wind - Punches.StrikeTime, landing at OnBy + Wind; draw snapshots at tick + View. No Juice.HitStop or SetPaused online (both stop timeScale). Arena reads Match.Phase and PixelView reads Game.Mode.Bout for excitement and drunkenness. | 3e002fe |
| RSB-T57 | 2026-12-23 | feature | closed | Third-person view of both robots with a slow camera, bars, names, round, who landed what, and a switch to either fighter's view. Opponent is a singleton (Awake sets I) that turns to PlayerRig.HeadBase and strikes at it: it needs a second instance with its own target. The near side has no rope, so the camera belongs there. Watchers have no seat or token and are a second late; somebody who arrives mid-bout gets snapshots but no earlier Phase event, so take the phase from the snapshot. | 3866a3f |
| RSB-T58 | 2026-12-23 | feature | closed | Waiting for NAME with a countdown, automatic Rejoin on a new NetClient with the held RoomId and Token, slow line warning, leave asks first because it's a forfeit. The Held phase event's "u" is just the current tick, so the server doesn't send the time left (20 s at a time, 60 s in all): count 20 s in the game, or add the real figure from Bout.HeldLeft to the messages, which needs a server deploy and maybe a Protocol.Version bump. | 4d8aaa6 |
| RSB-T59 | 2026-12-23 | feature | closed | Unity batch build (grep the log for Script error), whole bouts on localhost with one game fighting a bot and one watching, look at the pictures and fix hands, timing, text and camera; one short bout on the live server in a locked room named TEST, left empty; restore the owner's saves; README section and docs/online.md. | 62d5094 |
| RSB-T60 | 2026-12-23 | feature | closed | New Net/ServerAddress: -server URL, else server.txt beside the exe, else "not set up". BuildScript.Build writes server.txt from the "server" of tools/hosting/hosting.local.json (https://host becomes wss://host/ws) after a good build, and none if that file is missing; never commit or log the address. NetClient.Take: expose twice the "d" of each ping as Ping. New Mode.Online and OnlineMode (partial, order -50, reads flags in Awake) hooked in like StoryMode: Boot, Game.SetMode/BuildMenu/Choose/Update, Hud.OnGUI; ONLINE VS after STORY (10 items at size 20 end at 632). While typing, Game.Update must skip its M C V F keys as it does for WorkshopScreen.Naming; GameInput Confirm includes Space, Back includes Backspace, Up/Down include W/S. Typing: Keyboard.current.onTextInput, as WorkshopScreen.StartNaming. Lobby: name (Protocol.NameLength; kept, but not from a flag or -press session), rooms, HOST with optional name and password, JOIN, WATCH, join by number, letter picker for pads, plain refusals, TRY AGAIN, version mismatch ("no" with bye: NetClient.Problem has the words). A NetClient is one connection: make a new one to try again. Keyboard, mouse and pad. Photograph lobby, host form, picker, refusal, no connection. | 4d8aaa6 |
| RSB-T61 | 2026-12-23 | feature | closed | Room page: large number, both robots turning with names and stats (PartStats.Of), ping, ready marks, away, who's watching, last result, READY, CHANGE ROBOT (Garage.Robot and the ten in Roster.All), LEAVE, rematch by readying again. A room message holds corners (null when empty) with name, ready, away, ping, robot; read each with Protocol.ReadRobot(corner, "robot"), which can be null. WorkshopScreen's stand (BuildStage, Show, LateUpdate) is private and holds one robot: share or copy it for two. One clear method takes over on Protocol.Start for RSB-T56; for now a plain "bout in progress" page until the room message stops saying fighting. -online host\|join\|watch. Update docs/online.md's "still to come" line. Prove it with a local server and two games, and the bots; photograph the room with both robots. | 3549daa |
| RSB-T62 | 2026-12-23 | feature | closed | Online VS with observers works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T63 | 2026-12-23 | chore | closed | Boxer sheets for all ten fighters in Assets/Boxers, numbered as they are on the circuit | 9926011 |
| RSB-T64 | 2026-12-23 | chore | closed | Archive the superseded Pugiloid checkout and the 2026-12-18 Retro.ServoBout build, so Scrap Fighter is the only copy left | moved to D:\Projects\MindAttic.archive, no commit |
| RSB-T65 | 2026-12-24 | chore | closed | Play ScrapFighter with Auto.GamePlay and work out what would make it better and more fun | RSB-T67..T72 |
| RSB-T66 | 2026-12-24 | feature | closed | The pilot's view shifts its weight further and tilts, turns and dips the way a boxer's head does for the punch being thrown | 42a06bb |
| RSB-T67 | 2026-12-24 | feature | closed | Each opening offers a safe punch and a greedy one, so a combination is a decision and not a prompt to copy (playtest RSB-T65) | f651430 |
| RSB-T68 | 2026-12-24 | feature | closed | The key beside a gap fades out as the player learns it, and reading a gap unprompted hits harder (playtest RSB-T65) | 4fc55b4 |
| RSB-T69 | 2026-12-24 | feature | closed | Later fighters interrupt long chains and punish followed prompts, so the ladder gets harder (playtest RSB-T65) | ca6da4a |
| RSB-T70 | 2026-12-24 | feature | closed | The story puts the player's fists up in the first 30 seconds, then tells the opening scenes (playtest RSB-T65) | 83b1aed |
| RSB-T71 | 2026-12-24 | feature | closed | The result screen says what beat you and the one thing to try, with rematch first (playtest RSB-T65) | 62c9524 |
| RSB-T72 | 2026-12-24 | feature | closed | After the belt there is a reason to keep fighting: defences against tougher versions with mixed specials and quirks (playtest RSB-T65) | d4479b4 |
| RSB-T73 | 2026-12-24 | feature | closed | The story is a fleet of ships on a ten-year crossing to Tau Ceti | 56cf694 |
| RSB-T74 | 2026-12-24 | feature | closed | The in-game editor and ScrapFighter.Studio run on one shared backend | 6a08c5a |
| RSB-T75 | 2026-12-24 | chore | closed | Playtest and tune through the night of 2026-12-24 | c01cc02 |
| RSB-T76 | 2026-12-24 | fix | closed | The player's fists hang like dog paws; hold them up, clenched and angled in a boxing guard | 970840c |
| RSB-T77 | 2026-12-24 | feature | closed | The player's arms are one connected rig: hips, shoulders, elbow, wrist and fist, with fixed bone lengths, driving every punch | 970840c |
| RSB-T78 | 2026-12-24 | feature | closed | A reusable skeleton package for any Unity game: wire bones and joints together, with a physically limited human body, IK and ragdoll | 593c754 |
| RSB-T79 | 2026-12-25 | chore | wont-do | Owner: rename ScrapFighter to ScrapFighter.Game, to go along with ScrapFighter.Studio: folder, GitHub repo, tickets, release folder, links, memory and session folders | replaced by RSB-T81: the name is ScrapJockey.Game |
| RSB-T80 | 2026-12-25 | feature | closed | Owner: the game is ScrapJockey.Game beside ScrapJockey.Studio: 1 vs 1 duels fought by hired Scrap Jockeys, in a generation fleet halfway to Tau Ceti | children done |
| RSB-T81 | 2026-12-25 | chore | closed | Rename ScrapFighter to ScrapJockey.Game everywhere: code, exe, saves, server, folder, GitHub repo, tickets, release folder, links (replaces RSB-T79's ScrapFighter.Game) | 870e884 |
| RSB-T82 | 2026-12-25 | chore | closed | Robot Studio moves to the sibling ScrapJockey.Studio and compiles the shared editor from ScrapJockey.Game | 56724fc |
| RSB-T83 | 2026-12-25 | feature | closed | The story is rewritten: a sublight generation fleet at turnover, halfway to Tau Ceti; hired Scrap Jockeys settle quibbles and worse one against one; nobody shares a fighter; the ten-year crossing is reverted | ffe5d25 |
| RSB-T84 | 2026-12-25 | feature | closed | The in-game workshop modifies, repairs and assigns roles to the jockey's robot, on the backend it shares with the Studio; the Studio is for designing robots | 00bf3a5 |
| RSB-T85 | 2026-12-26 | feature | closed | Owner 2026-12-26: the machine is a Scrapper; purses buy repairs and upgrades, and it's tuned for speed, power or ability with the stats a real boxer has: stamina, speed, power, agility and so on | f2b94b8 |
| RSB-T86 | 2026-12-26 | feature | closed | Owner 2026-12-26: a Scrap Jockey wins the match and the prize, and takes side bets on the bout, such as three uppercuts landed in under a minute | b30350c |
| RSB-T87 | 2026-12-26 | feature | closed | Owner 2026-12-26: the Tau Ceti Expedition is a flotilla; every ship, captain and bridge crew is named, and so are the top 100 Scrap Jockeys, in the game and the bible | 40c817a |
| RSB-T88 | 2026-12-26 | feature | closed | Owner 2026-12-26: the Prose universe for the game holds the current story, with the terms Scrapper and Scrap Jockey, the ships, their bridge crews and the top 100 jockeys | 494b0e4 |
| RSB-T89 | 2026-12-26 | chore | closed | Owner 2026-12-26: play the story campaign from start to finish for a feel of the gameplay, write down what it was like and fix what is wrong | e4bca3c |
| RSB-T90 | 2026-12-26 | feature | closed | Owner 2026-12-26: name, biography and family tree of everyone aboard the twelve ships, crew and passengers; transfer requests that made bad blood, gangs and smugglers between the ships, riots and their years | 161778f |
| RSB-T91 | 2026-12-26 | feature | closed | Owner 2026-12-26: lots of debris, scrap and sparks flying from punches, rock-em sock-em, so it feels like machines smashing machines | 24c2128 |
| RSB-T92 | 2026-12-26 | feature | closed | Owner 2026-12-26: model the arena in place of the generic crowd graphic; how full it is depends on how important or popular the matter is; the crowd stays background and never overshadows the Scrappers | 31cb242 |
| RSB-T93 | 2026-12-26 | feature | closed | Owner 2026-12-26: at least 10 different announcers who speak in pairs and narrate the fights | 011d9a9 |
| RSB-T94 | 2026-12-26 | feature | closed | Owner 2026-12-26: the hand-built people are not good enough; every human in the story must be a free, ready-made human model, not one put together in code | 8b6e2b7 |
| RSB-T95 | 2026-12-26 | feature | closed | ScrapJockey works as one: wire its stories together and prove the feature's acceptance end to end | e4bca3c |
| RSB-T96 | 2026-12-26 | feature | closed | Professional boxing game works as one: wire its features together and prove the epic's acceptance end to end | e4bca3c |
| RSB-T97 | 2026-12-26 | feature | closed | Owner 2026-12-26: audio sliders for master, sound effects, music and voice, all at max to begin with; and ANNOUNCERS on the pause menu no longer throws the bout away | children done |
| RSB-T98 | 2026-12-26 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RSB-T99 | 2026-12-26 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T100 | 2026-12-26 | feature | closed | Owner 2026-12-26: the punch-drunk pixelation only starts when the pilot is below 50% health | children done |
| RSB-T101 | 2026-12-26 | fix | closed | Owner 2026-12-26: bosses wind their arms up at impossible angles; every Scrapper turns its hips and torso into its punches the way a boxer does, checked against real boxing | children done |
| RSB-T102 | 2026-12-26 | fix | closed | Owner 2026-12-26: on guard the backs of the pilot's clenched fists face the pilot, and the fist and body twist into the punch, checked against real boxing | children done |
| RSB-T103 | 2026-12-26 | feature | closed | Owner 2026-12-26: health comes back painfully slowly, to show that a Scrapper can shake off damage given enough time | children done |
| RSB-T104 | 2026-12-26 | feature | closed | Owner 2026-12-26: Scrappers move and shift their weight at all times, back and forth between the feet, so the other fighter can't tell where the next punch is coming from | children done |
| RSB-T105 | 2026-12-26 | feature | closed | Owner 2026-12-26: from real boxing, blocking a punch leaves that Scrapper open for a second to the punches its own arm isn't in the way of: block one from the left and the cross or the left uppercut is there, the left hook isn't; wrists turn over in every punch | children done |
| RSB-T106 | 2026-12-26 | feature | closed | Owner 2026-12-26: how far the trigger is pressed sets how strong a block is and the sticks set its height; the deeper a hand is into defence the longer it takes to punch, each hand on its own, so a full block costs something; and a Scrapper slows slightly when its punch is blocked | children done |
| RSB-T107 | 2026-12-26 | feature | closed | Owner 2026-12-26: the scanning effect that shows what is a danger is right, but in red it looks like damage; make it light blue | children done |
| RSB-T108 | 2026-12-26 | feature | closed | A Scrapper shakes off damage, painfully slowly | 1d62ec4 |
| RSB-T109 | 2026-12-26 | feature | closed | Scrappers shift from foot to foot all the time, so the next punch gives nothing away | 177d479 |
| RSB-T110 | 2026-12-26 | feature | closed | Wind-ups come from the hips and chest, inside what a shoulder can do | 45efeef |
| RSB-T111 | 2026-12-26 | feature | closed | The pilot's straights roll over palm down, and the fists wait turned | ab90ebc |
| RSB-T112 | 2026-12-26 | feature | closed | Four sound sliders, all full to begin with, and ANNOUNCERS on the pause menu no longer ends the bout | 1d697bd |
| RSB-T113 | 2026-12-26 | feature | closed | The punch-drunk pixels only start below half health | 026aac7 |
| RSB-T114 | 2026-12-26 | feature | closed | A blocked arm stays out: over it or under it, but a hook on that side hits it | 1ebaf8e |
| RSB-T115 | 2026-12-26 | feature | closed | Owner 2026-12-26: more screen static the lower your health gets, to show that disconnection is imminent, and video artifacts when critically low, under 15% | children done |
| RSB-T116 | 2026-12-26 | feature | closed | The pilot guards like a boxer: forearms out from the ribs, knuckles at the other one, thumbs in | a12cc0f |
| RSB-T117 | 2026-12-26 | feature | closed | A fist that is coming is light blue; red flashes are only damage | ea5ee0b |
| RSB-T118 | 2026-12-26 | feature | closed | Static thickens as health falls, and under 15% the picture breaks up | 651ed16 |
| RSB-T119 | 2026-12-26 | feature | closed | A block is as strong as it is deep, and a deep one is slow to punch out of | 68382dd |
| RSB-T120 | 2026-12-26 | feature | closed | Owner 2026-12-26: when your jab is knocked aside, that fist is out of place and can't jab, hook or uppercut until it's home, but the other side has an opening for a cross; so it's about reacting to the enemy | children done |
| RSB-T121 | 2026-12-26 | feature | closed | Owner 2026-12-26: LB and RB are quick leans left and right that cost the hands no time, and have to be timed like a parry or dodge: too early or too late and you take the punch | children done |
| RSB-T122 | 2026-12-26 | feature | closed | Owner 2026-12-26: fists in the ready position are a passive block that protects the face; LT and RT are the active block, a timed trigger press | children done |
| RSB-T123 | 2026-12-26 | feature | closed | Owner 2026-12-26: LB then RB leans left and goes under to the right, which puts you on the outside for a devastating right hook, on B on an Xbox pad; the pad's buttons go by the names on the pad that is plugged in | children done |
| RSB-T124 | 2026-12-26 | feature | closed | Owner 2026-12-26: footwork, circling, approach and retreat are automatic for both boxers. Stick flicks punch (up straight, side hook, down uppercut) as well as the buttons. Hold RB and flick either stick to dodge that way; hold LB and use either stick to block | children done |
| RSB-T125 | 2026-12-26 | feature | closed | A straight can be knocked aside, and the other hand's straight answers it | 1945929 |
| RSB-T126 | 2026-12-26 | feature | closed | A lean is a quick dodge that has to be timed | d8ea872 |
| RSB-T127 | 2026-12-26 | feature | closed | Fists at home are a passive block | dad4796 |
| RSB-T128 | 2026-12-26 | feature | closed | Lean, go under, and a devastating hook from the outside; the pad's own button names | 1b5ce49 |
| RSB-T129 | 2026-12-26 | feature | closed | Owner 2026-12-26: combinations build a multiplier, shown as a score during the bout, that is worked into the purse at the end: purse + purse x combo multiplier (for example 1.04) | children done |
| RSB-T130 | 2026-12-26 | feature | closed | Owner 2026-12-26: flicking a stick inward isn't a hook. It's a quick turtle block for that side, the glove to the ear like holding a phone. Outward stays the hook | children done |
| RSB-T131 | 2026-12-26 | feature | closed | Punch, block and dodge are three layers on the pad, and the feet look after themselves | 1aeba91 |
| RSB-T132 | 2026-12-26 | feature | closed | Named combinations raise a multiplier that's worked into the purse | bcb57a7 |
| RSB-T133 | 2026-12-26 | feature | closed | A flick inward holds the phone: a quick block with the glove at the ear | 76e4da9 |
| RSB-T134 | 2026-12-26 | feature | closed | Owner 2026-12-26: hold the phone to catch a hook, then counter straight away, as in Coach Jonnie Salmon's drill (youtube OX2fUtOml1I). A rule in the bout and a drill in the gym | children done |
| RSB-T135 | 2026-12-26 | feature | closed | Catching a hook on the phone sets up a strong counter, with a gym drill | 0110002 |
| RSB-T136 | 2026-12-26 | feature | closed | Owner 2026-12-26: every video tutorial and guide the fighting was studied from is credited, in the repo and in the game | children done |
| RSB-T137 | 2026-12-26 | feature | closed | ATTRIBUTIONS.md and a credits screen: the coaches, guides and tools the game was made with | 703d517 |
| RSB-T138 | 2026-12-26 | feature | closed | Owner 2026-12-26: the crowd reacts to heavy hits, recoiling in surprise or jumping up joyously, and the bigger the fight the more people there are in the terraced stands | children done |
| RSB-T139 | 2026-12-26 | feature | closed | The crowd recoils or leaps up at a heavy hit, and the stands fill with the size of the fight | 0a55a31 |
| RSB-T140 | 2026-12-26 | feature | closed | Owner 2026-12-26: WASD is the left stick, the arrows are the right stick, L1 or left Ctrl blocks, Space dodges. It's best on a controller | children done |
| RSB-T141 | 2026-12-26 | feature | closed | WASD and the arrows are the two sticks, left Ctrl blocks and Space dodges | 6a2d9b2 |
| RSB-T142 | 2026-12-26 | feature | closed | Owner 2026-12-26: every control can be rebound, keyboard and pad, for accessibility | children done |
| RSB-T143 | 2026-12-26 | feature | closed | A page to rebind every control on the keyboard and the pad, with one-button versions of the two-button moves | 9ef81e6 |
| RSB-T144 | 2026-12-26 | feature | closed | Owner 2026-12-26: a 256x256 Scrap Jockey icon, embedded in the game | children done |
| RSB-T145 | 2026-12-26 | feature | closed | A 256x256 icon of a Scrapper on guard, built into the exe | e331a18 |
| RSB-T146 | 2026-12-26 | feature | closed | Owner 2026-12-26: a fist that's coming glows in red, not light blue | children done |
| RSB-T147 | 2026-12-26 | feature | closed | A fist that's coming glows and pulses red instead of light blue; damage stays a quick flash | c8b105b |
| RSB-T148 | 2026-12-26 | fix | closed | Owner 2026-12-26: weird lines inside the boxing ring that shouldn't be there: the lamps' beams, ropes on the wrong side, and the tank showing through the canvas | children done |
| RSB-T149 | 2026-12-26 | fix | closed | No lamp beams through the ring, ropes on the left instead of behind the pilot, and a solid canvas | aaba1c8 |
| RSB-T150 | 2026-12-26 | fix | closed | Owner 2026-12-26: much of the crowd seems missing when the fight begins, and they all move in sync: each should move on their own, up to 250 ms after what sets them off, jeering, wincing or cheering | children done |
| RSB-T151 | 2026-12-26 | fix | closed | The crowd can be seen from the bell, and each of them cheers, winces or jeers in their own time | a9441ba |
| RSB-T152 | 2026-12-26 | feature | closed | Owner 2026-12-26: some bouts might only have 5 people, standing in the pit next to the ring; the crowd matters to the feel of the game; double the variety of audience members | children done |
| RSB-T153 | 2026-12-26 | feature | closed | Small bouts are watched by a few people standing in the pit, and the crowd has twice as many different people | 2c881db |
| RSB-T154 | 2026-12-26 | docs | open | Story list brought up to date | — |
