---
codex: 1
project: Retro.ServoBout
code: RSB
layer: stories
status: living
updated: 2026-12-16
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# Retro.ServoBout — User Stories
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
| RSB-T3 | 2026-12-16 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RSB-T4 | 2026-12-16 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T5 | 2026-12-17 | fix | closed | Bughunt: sweep the ServoBout source for real defects and fix each one | bughunt: pause/hit-stop input gating, per-bout AI timer reset, scanline texture leak |
| RSB-T6 | 2026-12-17 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| RSB-T7 | 2026-12-17 | feature | open | Intake works as one: wire its features together and prove the epic's acceptance end to end | — |
| RSB-T8 | 2026-12-17 | fix | closed | Bughunt (second pass): sweep the ServoBout source for real defects and fix each one | ServoBout -shots self-test (17/17) |
| RSB-T9 | 2026-12-17 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| RSB-T10 | 2026-12-17 | feature | closed | Boxer control scheme and stance-driven punching: six real punches (jab, cross, lead/rear hook, lead/rear body uppercut), triggers block, L1/R1 lean and roll under; power comes from stance (coil and weight) so punch order matters - jab loads the cross, the cross loads the left hook, the hook loads a twisting cross, a roll loads a full hook. Classic scheme kept on the same model. | ServoBout -shots self-test (17/17) |
| RSB-T11 | 2026-12-18 | feature | closed | Boxers drawn as layered sprites in 3D space: every robot part and the pilot's fists, arms and chest are flat sprites baked into per-part sprite sheets (16 turn x 5 tilt frames) so twists, hooks and punches toward the camera read as sprite frames, each part independent and readable | ServoBout -shots self-test (17/17, shots4) |
| RSB-T12 | 2026-12-18 | feature | open | Intake works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSB-T13 | 2026-12-18 | feature | closed | ServoBout: drop the Classic pad scheme (Boxer only), polish the segmented sprite boxers, and export a picture of each boxer and its move set to Assets/Boxers | ServoBout -gallery (6 boxer sheets) + -shots self-test (17/17) |
| RSB-T14 | 2026-12-18 | fix | closed | ServoBout bughunt: a cracked face plate stayed parented to the robot and slid round the ring after it as it stalked; its spark burst was offset in world space, off the face once the robot turned | ServoBout -shots self-test (17/17) |
| RSB-T15 | 2026-12-18 | feature | closed | Tour flag (--tour): a self-playing filmable showcase driven by the game's own bot through the player input path, looping modes and levels, high scores kept out of the real table, any key quits; run.ps1 Tour override; sounds for every player-facing event that lacked one | 838d579 |
| RSB-T16 | 2026-12-22 | feature | open | ServoBout plays, teaches and presents itself like a professional boxing game | — |
| RSB-T17 | 2026-12-22 | feature | open | Every punch from both hands on buttons or sticks, with combo power set by balance | — |
| RSB-T18 | 2026-12-22 | feature | closed | Balance from the average of foot turning scales combo power; jab, cross, hooks and uppercuts on D-pad+buttons or flicked on both analog sticks; input buffer, named combinations, feet and balance HUD, rumble | staged |
| RSB-T19 | 2026-12-22 | feature | closed | A gym mode that teaches each punch, the foot turn, balance and named combinations against a robot that does not hit back until the last lessons; bout stats for balance and best combo | staged |
| RSB-T20 | 2026-12-22 | feature | open | Balance-driven combinations works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSB-T21 | 2026-12-22 | feature | open | The boxers and the pilot's arms look like sleek, purpose-built fighting machines, not assembled junk | — |
| RSB-T22 | 2026-12-22 | feature | closed | Redraw all six robots and the pilot's gauntlets, arms and chest as sleek angular armour with tapered limbs; new taglines; no found objects | staged |
| RSB-T23 | 2026-12-22 | feature | open | Robot Studio: an Electron app that shows every part of a robot and lets the owner swap and reassemble them, saved for the game to use | — |
| RSB-T24 | 2026-12-22 | feature | closed | Every body part is its own piece in the game and the Studio: head, neck, upper torso, lower torso, shoulders, biceps, triceps, fists, pelvis, thighs, knees, ankles, feet (plus forearms and shins), with shared posing and part-swapping code | staged |
| RSB-T25 | 2026-12-22 | feature | closed | Robot Studio Electron app: 3D view of a robot assembled or exploded, a slot list, swap/remove/restore any part, save and load robots, fight one in the game | staged |
| RSB-T26 | 2026-12-22 | feature | closed | The pilot's own fists still look silly: drop the chest, and give the pilot detailed gauntlets (separate fingers, knuckles, thumb, wrist joint, sculpted forearm) held in a real boxing guard | staged |
| RSB-T27 | 2026-12-22 | feature | closed | Defence opens a weak spot, the right punch into it opens the next: block or dodge, read the opening, chain the counters | staged |
| RSB-T28 | 2026-12-22 | feature | open | Sleek robot fighters works as one: wire its stories together and prove the feature's acceptance end to end | — |
| RSB-T29 | 2026-12-22 | fix | closed | The built-in bot never throws the cross in the gym since it stopped swinging cold; -gym takes a lesson number to start at | staged |
| RSB-T30 | 2026-12-22 | feature | closed | Leaning and rolling under turn the feet and take a place in named combinations; the owner's sequence (jab, cross, slip right, roll under, left hook, right hook, jab, jab, right uppercut) is a named combination | staged |
| RSB-T31 | 2026-12-22 | fix | closed | The right leg turns inward and the feet look deformed; both legs should stand naturally in a boxing stance, in the game and the Studio | staged |
| RSB-T32 | 2026-12-22 | chore | open | Owner: rename repo and game to Pugiloid, not Retro.ServoBout; it is its own unique game, only borrowing the aesthetic from Teleroboxer. Folder, GitHub repo, exe, window titles, namespaces, docs, site and tour entries | — |
| RSB-T33 | 2026-12-22 | feature | open | The Robot Studio inside the game: beat a robot, win parts, build your own player robot whose stats come from its parts | — |
| RSB-T34 | 2026-12-22 | feature | open | Each part changes power, speed, armour, reach or balance; beating a robot wins some of its parts, kept in the save | — |
| RSB-T35 | 2026-12-22 | feature | open | In-game build screen for pad and keyboard: see the robot, swap owned parts, see the stats change, fight with it | — |
| RSB-T36 | 2026-12-22 | feature | open | More enemies, each with its own moveset, preferences, special attack and personal quirk, as in Punch-Out | — |
| RSB-T37 | 2026-12-22 | feature | open | Each robot has its own moveset, preferences, a telegraphed special attack and a quirk that can be exploited | — |
| RSB-T38 | 2026-12-22 | feature | open | More robots with their own original look, moveset, special and quirk | — |
| RSB-T39 | 2026-12-22 | feature | open | A shared charge every fighter spends on punches and wins back by defending, balance and rest, so nobody can punch their way to victory; the same rule for the player, the robots and an online opponent | — |
| RSB-T40 | 2026-12-22 | feature | open | Hits flicker the reception; the more punch drunk the pilot is, the more the cel shading wears off and the picture turns to 16-bit pixels | — |
| RSB-T41 | 2026-12-22 | feature | open | Two players join a room and box each other over the internet, others watch; a hub-and-spoke server on Hetzner like the OneThousandMiles one keeps it fair; every fighter follows the same rules | — |
| RSB-T42 | 2026-12-22 | feature | open | The fight rules as plain C# without Unity, driving player, robot and online opponent alike, so the server can run them | — |
| RSB-T43 | 2026-12-22 | feature | open | Rooms, codes, two fighters plus observers, authoritative bout, deployed beside the OneThousandMiles server | — |
| RSB-T44 | 2026-12-22 | feature | open | Host, join, watch; the bout played over the network | — |
| RSB-T45 | 2026-12-22 | feature | open | Robot Studio works as one: wire its stories together and prove the feature's acceptance end to end | — |
