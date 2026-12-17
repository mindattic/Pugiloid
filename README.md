# ServoBout

An original first-person robot-boxing game made in Unity 7. You pilot a fighting frame by remote,
and its two gauntlets sit in front of you, each worked by its own keys. Across the ring, every
opponent is stacked together from separate pieces of salvaged equipment into a rough humanoid:
paint cans for legs, a car battery for hips, a toolbox chest and a CRT-monitor head. The parts fly in and lock together at the bell,
collapse into a heap when the robot is knocked down, pull back together if it beats the count,
and burst apart on a knockout.

The whole game is drawn in four shades: black and three reds (`#000000`, `#550000`, `#AA0000`,
`#FF0000`). It renders at about 240 lines and is scaled up with scanlines on top. All meshes,
art and sound are generated in code at start-up, and the project imports no assets.

The design brief is [servobout.md](servobout.md).

## Play

| | Left fist | Right fist |
| --- | --- | --- |
| Jab (high) | W | I / Up |
| Body blow (low) | S | K / Down |
| Guard high (hold) | A | L / Right |
| Guard low (hold) | D | J / Left |
| Gamepad | LB jab, LT body, left stick up/down guards | RB jab, RT body, right stick up/down guards |

Dodge with Q / E (also U / O, or the d-pad). Hold Space to duck (also d-pad down or B).
Enter confirms and Esc / P pauses. Other keys: M sound, C scanlines, V full-resolution view,
F fullscreen.

### Reading a punch

Every robot telegraphs before it swings: the fist moves to a wind-up pose, flickers bright and
chirps. The pose tells you which punch is coming:

- **Jab:** the fist is pulled straight back. Guard high on that side, or dodge or duck.
- **Hook:** the fist is swung wide. Guard high on that side, or duck. Dodging won't escape it.
- **Uppercut:** the fist drops to the hip. Dodge, or guard high with both fists. Ducking into it
  costs half again.
- **Body blow:** the fist is cocked low. Guard low on that side, or dodge.

A blocked punch still does a little damage to you (12%).

### Hitting back

- Each robot guards one height at a time. A punch to the guarded height is blocked, so aim for
  the other one. Most robots learn: if you keep hitting one height, they move their guard to it.
- A punch that lands early in a wind-up is a **counter**. It does 1.6x damage and knocks the
  attack away. Late in the wind-up the punch is committed: your hit lands, but so does theirs.
- Three clean hits in quick succession stagger the robot and leave it open.
- Blocks and evasions charge the **Rush** meter. When it's full, your next punch becomes a
  ten-hit flurry at that height. You can't guard while it runs.

### Bouts

- A bout is three one-minute rounds. Between rounds you recover 35% of the armour you've lost,
  and the robot recovers 20%.
- A robot at zero armour is knocked down and counted. It may pull itself back together before
  ten. At zero armour you go down too: hammer the punch keys to fill the get-up meter before
  the count reaches ten.
- Three knockdowns end the bout as a T.K.O. If both fighters are standing at the last bell,
  the judges score damage dealt plus 20 points per knockdown.

### The circuit

There are six opponents, and each one teaches something the next one relies on:

1. **Rivet** (workshop scrap: paint cans, car battery, toolbox, CRT monitor, gear shoulders,
   sledgehammer fists). It only jabs and body blows, and changes its guard slowly.
2. **Kettledrum** (boiler room: tyre, hubcap, oil drum, pressure-cooker head, gauge shoulders,
   propane-tank fists). It throws heavy hooks and keeps its guard low.
   Every so often it vents: its lid blows, steam pours out, and its guard drops.
3. **Longshank** (street corner: traffic-cone feet, road barrier, road-sign chest,
   traffic-light head, bollard fists) has fast long jabs and uppercuts. It sways away from about
   one punch in five.
4. **Whirligig** (office floor: swivel-chair base, washing-machine torso, desk-fan head,
   spinning fan shoulders, floating shop-vac fists). Its fists float free, it throws three-punch combinations, and
   some of its wind-ups are feints.
5. **Bulwark** (scrapyard: cinder-block legs, pallet, fridge torso, microwave head, anvil fists).
   Its safe-door face plate stops every high punch until body
   blows crack it off.
6. **Ninefold** (the main stage: mic-stand legs, flight cases, amp-stack torso, studio-camera
   head, spotlight shoulders, amp-head fists) is the reigning champion. It feints, slips, aims at the side your guard doesn't
   cover, and punishes blocked punches with a fast counter.

Progress (how far you've reached), your win-loss record and your best winning time against each
opponent are saved between sessions.

## Build and run

- `.\build.ps1` builds the Windows player to `Build\Windows\ServoBout.exe` with Unity 7
  (`7000.0.0b1`) in batch mode. `.\build.ps1 -Target Setup` only sets the project up.
- `run.bat` / `run.ps1` is the standard menu: 1) Release deploys the build to
  `R:\Apps\Retro.ServoBout`, 2) Run starts the deployed copy.
- `ServoBout.exe -autoplay` lets the built-in pilot bot fight the circuit.
- `ServoBout.exe -shots <dir>` runs the self-test. The bot plays bouts against Rivet,
  Bulwark and Ninefold and saves 17 screenshots to `<dir>`. Then the game quits. Each shot logs
  its mean red level, so a build that renders a black window fails visibly.

## Layout

| Path | What |
| --- | --- |
| `Assets/Shaders/ServoShade.shader` | The one 3D shader: vertex-colour shade snapped to the four reds |
| `Assets/Scripts/Core` | Palette, mesh builder (flat-shaded solids plus edge lines), input, hit-stop and shake |
| `Assets/Scripts/Fight` | Roster (the six robots, part by part), the opponent's rig and AI, the pilot's fists, the bot, the match referee |
| `Assets/Scripts/World` | The wireframe ring and crowd, sparks and steam |
| `Assets/Scripts/UI` | The HUD and menus, the low-resolution pixel view |
| `Assets/Scripts/Flow/Game.cs` | Title, ladder, bouts, saves, and the `-shots` self-test |
| `Assets/Editor/BuildScript.cs` | URP asset, material, scene, player settings, and the batch build |
