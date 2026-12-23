# ServoBout

<!-- mindattic:showcase -->
[![Retro.ServoBout tour](https://mindattic.com/projects/retro-servobout/shots/retro-servobout-shot-00.jpg)](https://mindattic.com/projects/retro-servobout/)
<!-- /mindattic:showcase -->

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

You see your robot's arms (fist, piston forearm and upper arm, each its own piece) and the top
of its chest plate. Each hand throws three punches; the lead (left) hand's straight is the jab,
the rear (right) hand's is the cross.

The pad has two ways to punch. Pick one with **PAD PUNCHES** on the title or pause menu; it's remembered.

| Left / right hand | Keyboard | Pad: buttons | Pad: sticks |
| --- | --- | --- | --- |
| Jab / cross | W / I | D-up / Triangle | flick the left / right stick up |
| Hook | R / U | D-left / Circle | flick it sideways |
| Uppercut to the body | S / K | D-down / Cross (X) | flick it down |
| Block (hold) | A / L high, D / J low | L2 / R2 (crouched: low) | L2 / R2 (crouched: low) |
| Lean (hold); the other way from a lean rolls under | Q / E | L1 / R1 | L1 / R1 |
| Footwork | arrows | left stick | D-pad |
| Crouch | Space | right stick down (up stands tall) | Cross (Triangle stands tall) |
| Weight onto the lead / rear foot | Z / X | right stick left / right | Square / Circle |

Enter confirms and Esc / P (Options on a pad) pauses. Other keys: M sound, C scanlines,
V full-resolution view, F fullscreen. The pad rumbles with the hits.

New to it? **GYM** on the title teaches each punch, balance, combinations and defence in eight short lessons.

### Balance and combos

Every punch turns your feet. Right-hand punches turn you left, left-hand punches turn you right, and a jab
turns you half as far as the rest. **Balance is the average of your last four turns.**

- **Cycle your hands** and the turns cancel: the marker stays in the lit middle of the gauge and balance stays high.
- **Repeat one side** and the average swings out. Two crosses in a row leave you at about 40%, three at nothing.
- Low balance weakens every punch (down to 70%). Below 35% you're **off balance**: you move slower and their
  punches hit a quarter harder.
- Each punch **landed in a row** adds up to 8% to the next, for up to six punches. The bonus is multiplied by
  your balance, so the same combo is worth twice as much on good feet.
- A miss, a punch that falls short, a hit taken or a second's pause ends the combo. A blocked punch doesn't.
- A punch waits for your feet to plant. You can press the next one early and it goes at the right moment, but
  hammering the buttons outruns your feet and costs balance.

Your feet are drawn at the bottom left, next to the gauge. Left alone they settle back to centre, faster if you step.

Landing a **named combination** on at least 60% balance powers up its last punch, and the ones of three or more
punches rock the robot:

| Combination | Punches | Last punch |
| --- | --- | --- |
| One-two | jab, cross | +10% |
| Dig and hook | uppercut, hook with the other hand | +10% |
| One-two-three | jab, cross, left hook | +25% |
| Double jab, cross | jab, jab, cross | +25% |
| Two-three-two | cross, left hook, cross | +25% |
| Jab, dig, hook | jab, right uppercut, left hook | +25% |
| Dig, hook, cross | right uppercut, left hook, cross | +25% |
| One-two-three-two | jab, cross, left hook, cross | +40% |
| Four corners | left hook, right hook, left uppercut, right uppercut | +40% |

A robot kept rocked for a couple of seconds covers up and swings back.

### Power is stance

Your body carries a **coil** (shoulders and hips wound to load the rear hand or the lead hand)
and a **weight** (back on the rear foot or forward over the lead). Every punch is powered by the
stance it starts from and leaves you in a new one, so the order you throw them in decides how
hard they land:

- A **jab** winds the shoulders and loads the **cross** (a cross straight after a jab gets extra).
- The **cross** unwinds through, loads the **left hook**, and carries your weight
  forward. Two crosses in a row have nothing behind the second.
- The **left hook** pivots you back onto the rear foot and loads a twisting **cross**:
  jab, cross, hook, cross is the natural combination.
- **Leaning** or shifting your **weight** onto a side winds that side. **Lean the other way from
  a lean to roll under** a punch: you come up fully wound on that side (roll left, then the
  left hook). A crouch or a lean powers the uppercut on that side.
- **Block**, and the free hand is cocked to answer.

The hand that's loaded glows, and the stance gauge at the bottom left shows your feet, your
balance, the coil and the range. A punch with the whole body behind it is a **power** punch: it hits
harder and rocks the robot.

### Range

The robot turns to face you and walks you down if you back off. A straight reaches furthest; a
hook or an uppercut needs you in close, and in close a straight is jammed (less power). Out of
reach a punch falls **short**, theirs as well as yours: their jab reaches furthest. Stepping off
the line a punch was thrown at also dodges it.

### Reading a punch

Every robot telegraphs before it swings: the fist moves to a wind-up pose, flickers bright and
chirps. The pose tells you which punch is coming:

- **Jab:** the fist is pulled straight back. Block high on that side, or lean or duck.
- **Hook:** the fist is swung wide. Block high on that side, or duck or roll under it. A lean
  won't escape it.
- **Uppercut:** the fist drops to the hip. Lean, or block high with both fists. Ducking into it
  costs half again.
- **Body blow:** the fist is cocked low. Block low on that side, or lean.

A blocked punch still does a little damage to you (12%).

### Hitting back

- Each robot guards one height at a time. A punch to the guarded height is blocked, so aim for
  the other one. Most robots learn: if you keep hitting one height, they move their guard to it.
  A hook comes round the side of a high guard (it lands softened), and an uppercut to the body
  comes up under it.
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
- `ServoBout.exe -gym` opens straight in the gym, `-controls` on the controls screen.
- `.\tools\boxer-sheets.ps1` runs `ServoBout.exe -gallery <dir>`, which pictures every boxer in its guards
  (front, three-quarter and side), each punch it throws (the tell, then the strike from the front and the side),
  rocked, venting, celebrating and knocked down, and lays each one out as a captioned sheet in `Assets\Boxers`,
  with a line-up of all six in `0-lineup.png`.
- `ServoBout.exe -shots <dir>` runs the self-test. The bot plays bouts against Rivet,
  Bulwark and Ninefold and saves 18 screenshots to `<dir>`. Then the game quits. Each shot logs
  its mean red level, so a build that renders a black window fails visibly.

## Layout

| Path | What |
| --- | --- |
| `Assets/Shaders/ServoShade.shader` | The one 3D shader: vertex-colour shade snapped to the four reds |
| `Assets/Scripts/Core` | Palette, mesh builder (flat-shaded solids plus edge lines), input, hit-stop and shake |
| `Assets/Scripts/Fight` | Roster (the six robots, part by part), the opponent's rig and AI, the pilot's fists, feet and combinations, the bot, the match referee, the gym |
| `Assets/Scripts/World` | The wireframe ring and crowd, sparks and steam |
| `Assets/Scripts/UI` | The HUD and menus, the low-resolution pixel view |
| `Assets/Scripts/Flow/Game.cs` | Title, ladder, bouts, saves, the `-shots` self-test and the `-gallery` pictures |
| `Assets/Scripts/Core/SpriteKit.cs`, `Assets/Shaders/ServoSprite.shader` | Every boxer part baked to a sprite sheet (16 turns x 5 tilts) and drawn as a sprite in 3D space |
| `Assets/Boxers` | The boxer sheets (`tools/boxer-sheets.ps1`) |
| `Assets/Editor/BuildScript.cs` | URP asset, material, scene, player settings, and the batch build |
