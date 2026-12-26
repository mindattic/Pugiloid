# Scrap Jockey

<!-- mindattic:showcase -->
[![Scrap Jockey tour](https://mindattic.com/projects/scrapfighter/shots/scrapfighter-shot-00.jpg)](https://mindattic.com/projects/scrapfighter/)
<!-- /mindattic:showcase -->

An original first-person robot-boxing game made in Unity 7. The red-on-black look is a nod to the Virtual Boy; everything else is its own. You pilot a boxing machine by remote,
and its two gauntlets sit in front of you, each worked by its own keys. Across the ring stand ten
purpose-built fighters: athletic, angular machines in sculpted armour, with lit visors and glowing cores.
They step, turn their shoulders into punches and drive in behind them. Each is made of separate parts that fly in
and lock together at the bell, collapse into a heap at a knockdown, pull back together if the robot beats the count,
and burst apart on a knockout.

Everything is red on black. The ring and the HUD use four shades (`#000000`, `#550000`, `#AA0000`, `#FF0000`);
the armour is lit in finer steps of the same red. The picture is drawn at about 360 lines and scaled up with
scanlines on top. All meshes, art and sound are generated in code at start-up, and the project imports no assets.

The design brief is [docs/design-brief.md](docs/design-brief.md).

## Play

You see your machine's two fists, held up in a guard. Each hand throws three punches; the lead (left) hand's straight is the jab,
the rear (right) hand's is the cross.

It's best with a controller. The keyboard has the same layout: WASD is the left stick, the arrows are the right one, left Ctrl is L1 and Space is R1.

Your feet look after themselves. Both machines come in, give ground and circle by their own programs; you have the hands, the blocks and the dodges.

On a pad those are three layers that never share a button. **Punch:** flick a stick, one for each hand, or use the buttons. **Dodge:** hold R1 and flick
either stick. **Block:** hold L1 and push either stick, each for its own hand; how far you push is how deep the block is.

| Left / right hand | Keyboard | Pad: buttons | Pad: sticks |
| --- | --- | --- | --- |
| Jab / cross | W / up | D-up / Triangle | flick the left / right stick up |
| Hook | A / right | D-left / Circle | flick it outward |
| Uppercut to the body | S / down | D-down / Cross (X) | flick it down |
| Block (hold) | hold left Ctrl with that hand's keys: up high, down low, deeper the longer. Ctrl alone covers up lightly with both | L2 / R2, that side's stick for height | hold L1 and push: up high, down low. L1 alone covers up lightly with both |
| Hold the phone: a quick block, glove to the ear, that comes back by itself | D / left | D-right / Square | flick it inward |
| Dodge; the other way from a dodge rolls under | hold Space, press left / right | | hold R1, flick left / right |
| Duck | hold Space and down | | hold R1, hold a stick down |
| Step back | hold Space, press up | | hold R1, flick up |
| Weight onto the lead / rear foot | Z / X | | |

The table uses PlayStation names. The game itself uses the names on the pad you have: on an Xbox pad the triggers are LT / RT, the shoulders LB / RB,
Triangle is Y, Circle is B, Square is X and Cross is A.

**Every control can be changed**, for the keyboard and the pad: press Enter on the CONTROLS screen, or pick CONTROLS in a pause menu. Pick an action and press the new
key or button; if it's taken, the two swap. Dodging left or right, ducking, stepping back and blocking with one hand can each have one button of their own, so nothing
needs two at once. **BLOCK AND DODGE** can stay on from one press to the next instead of being held, and the sticks can be swapped. Esc and Start always pause and the
menus keep their own keys. It's all remembered, and PUT THEM ALL BACK undoes it.

Enter confirms and Esc / P (Options on a pad) pauses. Other keys: M sound, C scanlines,
V full-resolution view, F fullscreen. The pad rumbles with the hits.

**SOUND** on the title, the pause menu, a story scene's menu and an online bout's menu has four sliders: master, sound effects (the crowd too), music, and
voices (the announcers, and the ticks of the story's speakers). Up and down picks one, left and right moves it, or drag it. All start at 100% and are remembered.

New to it? **GYM** on the title teaches each punch, balance, combinations and defence in twelve short lessons.

### The dance: defend, read the gap, answer

A robot on guard gives away next to nothing: a punch thrown cold is blocked or barely marks it, and it answers sooner. **Its own punches
are what open it up.** Block one, or make it miss, and it leaves a gap. Brackets close in on the gap while it lasts, with
the punch that fits beside them.

| It throws | Block it and it leaves | Slip or duck it and it leaves |
| --- | --- | --- |
| Jab | its face: jab or cross; or the ribs on that side: uppercut | the temple on that side: hook over the arm |
| Hook | the ribs on that side: uppercut; or its face: jab or cross | the far temple: hook |
| Uppercut | the ribs on that side: uppercut; or its face: jab or cross | its chin: either uppercut |
| Body blow | its face: jab or cross; or the ribs on that side: uppercut | its face: jab or cross |

**The arm in the way.** A punch you block leaves the arm that threw it hanging out there for a second. Block one from the left and the
cross goes over it, or the left uppercut goes under it. The left hook doesn't: that arm is in the way, and you lose half the gap finding out.

Land the punch that fits and the robot moves, which opens the next gap:

- The **face** knocks its head back and lifts the chin.
- The **chin** does the most damage and stays up for a second uppercut. The same hand twice is fine.
- A **temple** makes it cover that side and bare the ribs on the other.
- The **ribs** fold it over, chin down on to an uppercut.

So one blocked jab can become cross, uppercut, uppercut, body, and the last punch of a full chain **breaks** it.
A punch into a gap squares your feet up, so it never costs balance. The wrong punch, or waiting, lets it cover up, and then
it swings back. Raising your guard just before the punch lands is a **perfect block**: no damage, and a longer gap.

**The markers fade.** Rivet, Auroch and Furnace come with the key to press. Kestrel to Cyclone show the marks without the keys. Bulwark, Vesper
and Sovereign show nothing: read how the robot stands. Head thrown back is the chin, arms apart is the face, a hand dropped on one side is
that temple, an elbow flung up is the ribs under it. An all-in gap still glints. A punch into a gap you read yourself hits harder: 12% with the marks, 25% with nothing, and it charges
the Rush meter faster. **GAP MARKERS** on the pause menu (or left / right on the controls screen) keeps the keys on for everyone, without the extra.

**Safe or all in.** The second gap of every chain, and some later ones, comes with another beside it, marked with a diamond:

- The **safe** punch goes in the brackets as usual, and the chain goes on to the break.
- The **all-in** punch does about as much as most of what was left of the chain, and ends it. Its gap closes in about half the time. Come
  late and the robot is already swinging.

Follow the chain when you're fresh and reading it well. Go all in when you're low on charge, nearly out of round, or one big hit from a knockdown.

**Late fighters fight back.** From Cadence up, following the gaps isn't enough:

- **It swings back.** In the middle of a chain it throws a punch instead of leaving the next gap. You can't counter that one, but block or slip it and
  the chain goes on from where it was.
- **Bait.** Cyclone, Vesper and Sovereign sometimes let their hands hang halfway, shimmering, before the gap is real. Hit it then and you're hit back. Wait
  for the hands to drop.
- **It remembers.** Start two chains running with the same two punches and Vesper and Sovereign swing back every time.

Two other things open it: a **counter** (one punch timed into its wind-up; mashing doesn't count), and landing a whole
named combination of three or more punches.

### Balance and combos

Every punch turns your feet. Right-hand punches turn you left, left-hand punches turn you right, and a jab
turns you half as far as the rest. **Balance is the average of your last four turns.**

- **Cycle your hands** and the turns cancel: the marker stays in the lit middle of the gauge and balance stays high.
- **Repeat one side** and the average swings out. Two crosses in a row leave you at about 40%, three at nothing.
- **Dodging counts.** A slip turns your feet toward the side you lean to, and a roll under twice as far, so
  slipping away from a swung-out marker brings it back to the middle.
- Low balance weakens every punch (down to 70%). Below 35% you're **off balance**: you move slower and their
  punches hit a quarter harder.
- Each punch **landed in a row** adds up to 8% to the next, for up to six punches. The bonus is multiplied by
  your balance, so the same combo is worth twice as much on good feet.
- A miss, a punch that falls short, a hit taken or a second's pause ends the combo. A blocked punch doesn't.
- A punch waits for your feet to plant. You can press the next one early and it goes at the right moment, but
  hammering the buttons outruns your feet and costs balance.

Your feet are drawn at the bottom left, next to the gauge. Left alone they settle back to centre, faster if you step.

Landing a **named combination** on at least 60% balance powers up its last punch, and the ones of three or more
punches open the robot up:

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
| Double jab, dig | jab, jab, right uppercut | +25% |
| One-two, under, hook | jab, cross, *duck or roll under*, left hook | +40% |
| Under, hook, hook | jab, cross, *under*, left hook, right hook | +50% |
| **Fundamentals** | jab, cross, *under*, left hook, right hook, jab, jab, right uppercut | +80% |
| Four corners | left hook, right hook, left uppercut, right uppercut | +40% |

After a broken chain it covers up for a few seconds and swings back.

### Charge

Under each fighter's armour is a **battery**, and both of you live by the same rules:

- Every punch spends charge: a jab least, an uppercut most, and up to 60% more off balance.
- It comes back when you stop punching, more slowly behind a guard.
- **Defence pays.** A block, a perfect block or a dodge gives you charge and takes some from the puncher. So does a
  punch into an opening, which covers most of its own cost.
- Body blows drain it faster than head shots.
- Run it flat and your punches still go out with as little as a third of their power, and no combination counts. A robot that runs low covers
  up until it has recovered.

### Punch drunk

**The line to your machine gets worse with its health.** Static comes in with the first damage and thickens all the way down. Under 15% the picture itself
breaks up: blocks of it stick in the wrong place and lines smear across. The next good punch may cut you off.

Each hit you take breaks up the reception for a moment. Below 50% health the armour starts to lose its outlines and
clean shading, more with every hit, until the picture is coarse, dithered 16-bit pixels. It clears as the last hits wear off and between rounds.

Damage wears off by itself while the round runs, painfully slowly: about 12% of a full bar in a minute, for both Scrappers.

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

You feel it from inside, too: your head goes where a boxer's does for that punch. It slides off the line behind a jab, drops
in over the lead foot with a cross, whips round and tips with a hook, and sinks and comes up with an uppercut.

The hand that's loaded glows, and the stance gauge at the bottom left shows your feet, your
balance, the coil and the range. A punch with the whole body behind it is a **power** punch and hits
harder.

### Range

The robot turns to face you and walks you down if you back off. A straight reaches furthest; a
hook or an uppercut needs you in close, and in close a straight is jammed (less power). Out of
reach a punch falls **short**, theirs as well as yours: their jab reaches furthest. Stepping off
the line a punch was thrown at also dodges it.

### Reading a punch

Every robot telegraphs before it swings: the fist moves to a wind-up pose, glows red and throbs, and
chirps. A glow with a halo round it is always a fist that's coming; damage is only ever a quick flash. The pose tells you which punch is coming:

- **Jab:** the fist is pulled straight back. Block high on that side, or lean or duck.
- **Hook:** the fist is swung wide. Block high on that side, or duck or roll under it. A lean
  won't escape it.
- **Uppercut:** the fist drops to the hip. Lean, or block high with both fists. Ducking into it
  costs half again.
- **Body blow:** the fist is cocked low. Block low on that side, or lean.

**Leaning is a timed dodge.** A lean is quick and comes back by itself, however long the button is held: your head is off the line for about a quarter
of a second. Lean too early or too late and you take the punch. It costs your hands nothing, so you can punch all the way through it.

**Lean, go under, hook.** Dodge left and then right (on a pad, hold R1 and flick left, then right) and you go under the punch and come up outside it, wound all the way. The right hook from
there is the hardest single punch in the game, and a guard doesn't soften it. Right then left does the same for the left hook. It's worth one hook, thrown
within most of a second.

**Two kinds of block.** Fists at home in the ready position are a passive one: they take about a fifth off a jab or hook to that side of the face. A fist that's
out on a punch isn't there to do it. The trigger is the active one.

**How deep to block.** How far the trigger is down is how strong the block is. All the way in, 12% of the punch still gets through; barely
in, about half. But a hand has to come out of its block before it can punch, about a quarter of a second from all the way in and a third of that from a
third in. Each hand is on its own: bury the left behind a full block, keep the right only a little way in, and the right is ready to answer. On the
keyboard a block goes deeper the longer the key is held. While a trigger is down, the stick on that side moves the block between ribs and brow.
A block also jars the Scrapper that threw: it is a little slower for about a second.

### Hitting back

- Each robot guards one height at a time. A punch to the guarded height is blocked, so aim for
  the other one. Most robots learn: if you keep hitting one height, they move their guard to it.
  A hook comes round the side of a high guard (it lands softened), and an uppercut to the body
  comes up under it.
- **Knocked aside.** Some straights are swept away instead of blocked. That fist is out of place and can't do anything until it's home, but the arm
  that swept it has left its guard: for three quarters of a second your other hand's straight goes right in. Jab swept, throw the cross.
- A punch that lands early in a wind-up is a **counter**. It does 1.6x damage and knocks the
  attack away. Late in the wind-up the punch is committed: your hit lands, but so does theirs.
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

- Lose, and the result names the punch that did you the most damage and what stops it. **Tab** (Select on a pad) goes straight into a rematch.

### Specials and quirks

Every fighter boxes its own way: the punches it strings together, its rhythm, its range, and what it does when it's hit, blocked or
keeps seeing the same punch. Each one also has two things of its own:

- **A special.** Its name comes up under the clock, with a bar running down to the punch, while the robot holds a pose it uses for nothing
  else. It has **one right answer**: everything else gets hit, hard. Answer it and you get the longest opening that fighter ever gives.
  It costs the robot extra charge, and it can't come more than about once in ten seconds. The first four fighters show you the
  answer from the start; the others only once their special has caught you.
- **A quirk.** A habit it can't help, which you can learn and use. The ladder doesn't tell you what it is until you've won. Your
  corner might, after the first round.

A robot winding up a special is braced: punching it doesn't stop it, unless that is the right answer.

### The circuit

There are ten opponents, and each one teaches something the next one relies on:

1. **Rivet**, a gym-built sparring frame with an open headguard and a round core. Jab, jab, body blow, in that order, for ever; its
   gloves knock together before the body blow. *Drop Hammer:* a fist straight up over its head. Lean aside.
2. **Auroch**, a hunched, horned bruiser. It swings hooks in pairs, mostly from its right. Three punches to its head in a row and it
   sees red: no guard, wild swings, longer openings. *Stampede:* it lowers its horns and stamps twice. Step off its line.
3. **Furnace**, a broad brawler with a glowing grille that hooks to the head and body up close. Every seventh punch overheats it and
   it has to stop and vent. *Backdraft:* it breathes in with its fists at its hips. Block low with both hands.
4. **Kestrel**, a small, winged flyer with a hooked beak. It darts in with straights and flies back out of reach. Every second hit it
   lands, it stops to show off. *Stoop:* arms spread, up on its toes, then a dive. Duck.
5. **Stiletto**, tall, narrow and still, with a raked crest. Fast long straights, and an uppercut if you duck. When it sways off a
   punch it always jabs straight back. *Thread the Needle:* one fist drawn right back. Lean away from that fist.
6. **Cadence**, a clockwork fighter with a tuning fork for a helmet and weights on its shoulders. Three-punch phrases, dead on the
   beat. A perfect block knocks it out of time. *Downbeat:* four clicks, its fists climbing. Both hands high on the last.
7. **Cyclone**, a rounded racing shell with turbines in its shoulders. Bursts of three with feints in them, then a breather. Make it
   miss twice running and it goes dizzy. *Twister:* its fists whirl, then four hooks. Duck and stay down.
8. **Bulwark**, a siege-plated super heavyweight that throws one heavy blow at a time. Its face plate stops every high punch until body blows
   crack it off; after that, two clean shots to the head make it cover its face and bare its ribs. *Portcullis:* both arms up.
   Uppercut the body before they come down.
9. **Vesper**, a dark, hooded counter-puncher in a mantle of plates. It waits, then swings at the side you last punched from; its
   head turns that way first. *Lights Out:* its lights go dark and its hands drop. It's bait. Don't punch.
10. **Sovereign**, the reigning champion, with tiered shoulders and three blades on its helmet. It feints, slips, aims at the side your
    guard doesn't cover, and answers with whatever punch you just landed. *Royal Decree:* fists crossed over its brow. It breaks a
    guard that's waiting, so raise both hands at the last moment.

Progress (who you've beaten), your win-loss record and your best winning time against each
opponent are saved between sessions.

### Title defences

Beat all ten and **DEFEND THE TITLE** opens on the title screen. Challengers come one after another, each built from the ten fighters' parts, moves,
specials and quirks, and each a little harder than the last. The run ends with your first loss, and your longest is kept. A defence wins no parts and
stays off your win-loss record.

## The story

**STORY** is first on the title. You are a Scrap Jockey: part gladiator, part mechanic, part pilot, hired to settle other people's quarrels one against one.
The Tau Ceti Expedition, which everybody aboard calls the Flotilla, is twelve sublight ships, 120 years into a 240-year crossing. Nobody sleeps through it. A civil war between the ships ended with one rule: no
one fights with their own hands, and each side sends one jockey in one machine. In seventy days the Flotilla turns round to start slowing down, and every quarrel
aboard has to be settled first. You drive for Arc Nine, the salvage ship. People call you Nine.

- **It opens with your gloves on.** Bettany talks you through a jab, a one-two, a block and the first gap in a practice frame, then the story starts. Tab
  (Select) skips a step.
- **Ten quarrels, ten duels**, against the same ten fighters. You fight for the right to eat in Concourse 7B, two degrees on a thermostat, Sharie B.
  Antoine-Desseray's hand in marriage. The Clerk reads both claims before the bell, and says how it was settled after.
- **Losing never ends it.** The matter goes against you for now, the Clerk enters an appeal, and you fight it again.
- **Between rounds** you see your corner, which has something to say about the fighter in front of you. The people you beat come and stand by you.
- **Between fights** the docket shows what's settled, who hired you, who stands with you and how long there is until the Flotilla turns. The workshop is one press away.
- **THE FLOTILLA**, on the same page, is the hundred best Scrap Jockeys, with you climbing them, and the twelve ships with their bridge crews.
- **Story wins earn parts** just as circuit wins do. They don't count on the circuit's ladder, record or best times.
- There is one real choice, after the ninth bout.
- **The people, the places and the crowd are stills**, made with Midjourney and coloured in the game's reds. `tools/portraits` has the wording of every one and makes the game's copies.

It saves as you go, apart from the circuit. Leave in the middle of a scene and that part starts again; leave in the middle of a bout and the matter is read again.

| In a scene | Keyboard and mouse | Pad |
| --- | --- | --- |
| Finish the line, then the next | Enter, Space, click | X (Cross) |
| Skip the scene | Tab | Select |
| What was said | up | D-pad up |
| Menu | Esc | Start, Circle |

**The announcers.** Every bout has a booth: two of the twelve announcers, one from each ship, who work in six pairs. They call what just happened and answer each other, out loud
and as a caption under the clock. In the story each pair has a stake in the fighters they know. Turn them off with **ANNOUNCERS** on the title or the pause menu. What they say is in
`tools/ringside/lines.txt`; `tools/ringside/speak.py` speaks it with [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) (Apache 2.0) on your own machine.

**The Well** is a drained water tank with benches all the way up. How full they are goes by the matter: five people standing in the pit for a quarrel over soup, everybody for a ship's future. A heavy hit goes
through them: some leap up cheering, some are thrown back in their seats and some lean in and jeer, each in their own time, more of them the harder it was.

How the campaign plays from end to end is in [docs/campaign-playthrough.md](docs/campaign-playthrough.md). The people and facts are in [docs/story-bible.md](docs/story-bible.md), and every word said is in `Assets/Scripts/Story/StoryScript.cs` and `StorySeason.cs`.

## The workshop: build your own Scrapper

Your machine starts as **ARC-9**, built from Rivet's parts. Beat a fighter on the circuit and you win some of its parts:
three the first time, one for each rematch, never one you already have. A left and right pair counts as one part. Rivet has
nothing to give, as you own its parts already. If you'd beaten fighters before there were parts to win, theirs are waiting for you.

Open the **WORKSHOP** from the title, from the ladder (Tab / Select) or after a loss. Pick a slot, go through whose part could fill it
and watch the robot and its stats change, then fit it. Locked parts can be tried on for a look, and say whom to beat. You can also
randomise from the parts you own, put back stock, fit left and right separately, and rename the robot. It saves as you go.

| | Keyboard and mouse | Pad |
| --- | --- | --- |
| Choose a slot | up / down, W / S, click, wheel | D-pad or left stick |
| Try the next part | left / right, A / D, point at it | left / right, L1 / R1 |
| Fit it, or repair it if it's on and dented | Enter, click | X (Cross) |
| Put it down, then leave | Esc | Circle |
| Turn the robot | Q / E, drag | right stick |
| Both sides at once, or one | Tab | Select |

**Money.** Every bout that pays (the circuit, the story and title defences) has a **purse** in scrap: 45 for a win and 30 for a loss at the bottom, 8 and 2 more
for each place further up. Before the bell there's **the slate**, with three side bets chalked on it: one likely, one fair and one long, such as three uppercuts
landed inside a minute. Take any, or none. They cost 5, 8 and 12 if they lose, which comes out of the purse, so a bout never costs you more than it pays. The ones
you took are under your battery during the bout.

**Hold the phone.** Flick a stick inward and that glove goes tight to your temple and ear, elbow on the ribs, as if there were a receiver in it, then comes back
by itself. It stops a hook on that side like a full block. A straight only meets a partial one, and an uppercut comes up between the hands.

**Catch and counter.** Catch a hook on the phone and its arm is round your glove for a moment. A punch thrown in the next 0.9 seconds hits half as hard again
and counts as a combination for the purse. The free hand's straight is the one that fits. The gym has a drill for it.

**Combinations pay.** Every named combination you land raises a multiplier, shown at the bottom right as it grows, and the purse is multiplied by it at the end:
a purse of 100 at X1.04 pays 104. A one-two adds 0.01, a jab, cross, left hook 0.025 and the fundamentals 0.08. The same one again adds half, then a third, so it
pays to know several. It stops at X1.50.

**Repairs.** The more you're hit, the more dents, 5 to 27 a bout, on whatever was hit: head, body, and always some on the arms. A dent costs 1 scrap to repair. A part
can take 25 dents, and does less of its job with each; a Scrapper dented all over is 12% down. Repair one part by choosing the one that's fitted, or everything
with **REPAIR ALL**. Dents stay with the slot if you change the part.

**Tuning.** What's left over makes your Scrapper better, for good, in what a boxer trains: power, speed, toughness, stamina, agility and recovery. Each has five levels, costing 25,
40, 60, 90 and 130 scrap and worth 2.5% each. Agility also makes your footwork quicker.

**Roles.** Give your robot a job and it trades a little of one stat for another:

| Role | Power | Speed | Toughness | Stamina | Agility |
| --- | --- | --- | --- | --- | --- |
| All-rounder | | | | | |
| Brawler | +5 | -5 | +3 | -3 | |
| Out-boxer | -5 | +5 | -3 | | +3 |
| Counter | | +3 | -5 | +5 | -3 |
| Tank | -4 | -4 | +6 | | +2 |

Roles, tuning and dents count against the machine only. Online, a robot is just its parts.

Stats are against an all-Rivet robot at 100, and the parts add up to between 75 and 135:

- **Power**: how hard you punch. Mostly fists and upper arms.
- **Speed**: how fast your hands go out and back, your feet plant and you walk. Mostly arms, some legs.
- **Toughness**: how much of a hit gets through. Head, shoulders and torso.
- **Stamina**: a bigger battery that fills faster, and cheaper punches. Mostly the torso.
- **Agility**: how far your feet can swing before it costs you. Legs, pelvis and lower torso.
- **Recovery**: how fast you clear when you're **punch drunk**. Head and neck.

A whole robot of one fighter's parts comes to:

| Parts | Power | Speed | Toughness | Stamina | Agility | Recovery |
| --- | --- | --- | --- | --- | --- | --- |
| Rivet | 100 | 100 | 100 | 100 | 100 | 100 |
| Auroch | 122 | 81 | 108 | 88 | 112 | 84 |
| Furnace | 120 | 85 | 110 | 86 | 102 | 88 |
| Kestrel | 86 | 122 | 76 | 118 | 104 | 116 |
| Stiletto | 88 | 126 | 80 | 115 | 96 | 110 |
| Cadence | 94 | 98 | 95 | 112 | 108 | 106 |
| Cyclone | 84 | 119 | 87 | 124 | 91 | 120 |
| Bulwark | 126 | 75 | 128 | 75 | 112 | 80 |
| Vesper | 105 | 102 | 89 | 114 | 94 | 112 |
| Sovereign | 108 | 105 | 112 | 80 | 105 | 114 |

The fists and forearms you fit are the ones you see in front of you, on arms joined to your shoulders and hips: a punch turns the whole body. Your robot goes into the circuit, the gym and `-robot` bouts;
only your own circuit and story bouts win parts, and only circuit bouts go on your record.

## The workshop: design an opponent

The workshop's other side, **OPPONENTS**, lists the ones you've made. Start a new one from any of the ten fighters or a random one,
then change what you like. Every fighter's parts are there from the start: only your own robot is held to what you've won.

- **Moves, special and quirk** can each come from a different fighter. Each says what it is in a line, and a special says what answers it.
- **Toughness, speed, aggression and special rate** go two steps either way from the fighter you started from.
- **Parts** change its looks and its numbers, by the same stats as yours, measured against the fighter you started from. Any part can
  be left off (NONE).
- **Difficulty** runs from 1 (about Rivet) to 10 (about Sovereign). However you set it, its armour, damage, speed and pauses stop at
  fixed limits.

**FIGHT** is one bout, off the record, and wins no parts. Afterwards, or from the pause menu, WORKSHOP takes you back to the list.

| | Keyboard and mouse | Pad |
| --- | --- | --- |
| My robot / opponents | 1 / 2, click the tab | L2 / R2 |
| Choose an opponent, or a row | up / down, W / S, click, wheel | D-pad or left stick |
| Fight, edit, copy or delete | left / right then Enter, click | left / right then X (Cross) |
| Undo / redo a change | Z / Y | Triangle / L3 |
| Back | Esc | Circle |

They're saved as you change them, one file each, in the folder Robot Studio uses, so robots made in either show up in both.
A shared file goes in the same folder; one that's damaged is listed but can't be fought.

**Robot Studio** is the design tool, in a repo of its own that sits beside this one, [ScrapJockey.Studio](https://github.com/mindattic/ScrapJockey.Studio)
(`..\ScrapJockey.Studio\run.bat`). It shows the robot in 3D to turn, explode and take apart, and its **Fighting** tab has the moves, special, quirk and temper.
Point at a part or a choice to see what it would do before you fit it. Studio saves when you tell it to; the workshop saves as you go.

Both run on the same code, `Assets/Scripts/Editing`: `EditSession` makes, undoes and saves every change, and the slots, stats, difficulty,
names and files are all decided beside it. Studio compiles those files where they are, and its build stops if one is left out or copied.

## Online

Two people can box each other with their own robots while others watch, through a small room server that referees every bout by the same rules for both.
Choose **ONLINE VS** on the title: open a room or join one, pick a robot, and box or watch from ringside. How it works, how to run it and how to put it on a server: [docs/online.md](docs/online.md).

## Build and run

- `.\build.ps1` builds the Windows player to `Build\Windows\ScrapJockey.Game.exe` with Unity 7
  (`7000.0.0b1`) in batch mode. `.\build.ps1 -Target Setup` only sets the project up.
- `run.bat` / `run.ps1` is the standard menu: 1) Release deploys the build to
  `R:\Apps\ScrapJockey.Game`, 2) Run starts the deployed copy.
- `ScrapJockey.Game.exe -autoplay` lets the built-in pilot bot fight the circuit. Its bouts win no parts and stay off the record.
- `ScrapJockey.Game.exe -robot <file.json>` fights a robot saved in the workshop or Robot Studio: one bout, off the record.
- `ScrapJockey.Game.exe -fight <name>` is one bout against that fighter (`-fight vesper`), off the record. Add `-autoplay` to watch the bot.
- `ScrapJockey.Game.exe -trial 20 -fight vesper -batchmode -nographics` has the bot box that fighter 20 times, faster than real time and off the record, and logs
  each bout and the average. `-skill 0.7` and `-greed 0.5` (how often it goes all in) set the bot.
- `ScrapJockey.Game.exe -defend` opens on the first title defence, whoever you've beaten. Add `-press` or `-autoplay` and nothing is saved.
- `ScrapJockey.Game.exe -gym` opens straight in the gym (`-gym 9` at lesson 9), `-controls` on the controls screen.
- `ScrapJockey.Game.exe -workshop` opens the workshop with every part unlocked, and `-workshop opponents` on the opponents, with three
  random ones to look at if you have none. Nothing done in that session is saved.
- `ScrapJockey.Game.exe -story <n>` starts the story at settlement n (0 the practice and the opening, 11 the ending). `-scene <name>` plays one scene, such as
  `opening`, `3-well`, `9-truth`, `10-lost`, `end-kept` or `last`; a wrong name lists them all in the log. `-scene season` is the docket and
  `-scene corner` the corner between rounds; add `-story <n>` to say how far in. `-story-auto` turns the pages itself and lets the bot box,
  `-story-auto scenes` goes past the bouts as won, and `-story-auto kept` does that and leaves the file shut. None of these save anything.
- `ScrapJockey.Game.exe -campaign <dir>` has the bot play the whole story from an empty garage to the credits, repairing, tuning and betting as it goes, with a
  picture in `<dir>` every few seconds (`-every 6`). The log says how each bout went. `-campaign -quick` skips the scenes and boxes as fast as it can. `-skill 0.85`
  sets the bot. Nothing is saved.
- `ScrapJockey.Game.exe -press "2:down 2.5:enter 6:w"` taps those keys at those seconds, for checking a screen with nobody at the keyboard, even behind other windows. It saves nothing, unless `-save-opponents` lets the workshop write its opponents' files.
- `.\tools\boxer-sheets.ps1` runs `ScrapJockey.Game.exe -gallery <dir>`, which pictures every boxer in its guards
  (front, three-quarter and side), each punch it throws (the tell, then the strike from the front and the side),
  its special, rocked, celebrating and knocked down, and lays each one out as a captioned sheet in `Assets\Boxers`,
  with a line-up of all ten in `0-lineup.png`.
- `ScrapJockey.Game.exe -shots <dir>` runs the self-test. The bot plays bouts against Rivet,
  Bulwark and Sovereign and saves 18 screenshots to `<dir>`. Then the game quits. Each shot logs
  its mean red level, so a build that renders a black window fails visibly.

## Layout

| Path | What |
| --- | --- |
| `Assets/Shaders/ServoShade.shader` | The arena's shader: vertex-colour shade snapped to the four reds |
| `Assets/Shaders/ServoMetal.shader` | The armour's shader: lit flat facets, highlight, rim light, glow and a black outline round every plate |
| `Assets/Scripts/Core` | Palette, mesh builder (flat-shaded solids plus edge lines), `MetalBuilder` (lofted bodies, bevelled plates, rods) and `MetalPart`, input, hit-stop and shake |
| `Assets/Scripts/Fight` | Roster (the ten fighters), Movesets (what each one throws, its special and its quirk, as data), Chassis (the shape of every body part), Rigging (joints and posing), Garage (your robot and the parts you've won), the opponent's rig and AI, the pilot's fists, feet and combinations, the bot, the match referee, the gym |
| `Assets/Scripts/Editing` | What the workshop and Robot Studio share, with nothing of Unity's but its maths: EditSession (a robot being changed, undo, saving), RobotStore and PlanJson (the robots folder and its files), Slots, Traits, Designs, Readout (stats and difficulty), Condition (dents and repairs), Roles, Workshop (robots made of other robots' parts) |
| `Assets/Scripts/Rules` | What the game and the online server share, with no Unity in it (its own assembly): parts and what they're worth, robot files, punches, openings, combinations, feet, charge, and a whole bout between two pilots |
| `Assets/Scripts/Net` | The game's line to that server, and where the server is |
| `Assets/Scripts/Online` | ONLINE VS: OnlineMode (the lobby, the room and what comes next), OnlinePages and OnlineTyping (how they look, names and passwords), RobotPair (both robots on their stands), OnlineBout (a refereed bout on this screen; the rigs' side of it is Fight/PlayerRigNet and Fight/OpponentNet) |
| `Server` | The room server and its test bots |
| `Assets/Scripts/World` | Arena (the ring, the tank round it and however many have come), Effects (sparks, scrap that comes off and stays on the canvas, steam) |
| `Assets/Scripts/UI` | The HUD and menus, the workshop screen, the low-resolution pixel view |
| `Assets/Scripts/Flow` | Game (title, ladder, bouts, saves, the `-shots` self-test and the `-gallery` pictures), Slate (the side bets), Campaign (the bot plays the story), RobotFiles (the game's hold on the robots folder) |
| `Assets/Scripts/Story` | The story: StoryScript and StorySeason (every word), StoryStage (the stills, and how they're framed and lit), Flotilla and StoryBoard (the ships and the hundred best jockeys), StoryMode and StoryPages (what comes next, and the words over it), StoryAudio, StorySave |
| `Assets/Scripts/Ringside` | The announcers: who is in the booth and when they speak |
| `Assets/Boxers` | The boxer sheets (`tools/boxer-sheets.ps1`) |
| `Packages/com.mindattic.unity.skeleton` | The skeleton behind the pilot's arms: bones, joint limits, reaching and physics, for any Unity game. It has its own README |
| `Assets/Editor/BuildScript.cs` | URP asset, material, scene, player settings, and the batch build |

## The parts

Every robot is built from the same slots, and any of them can come off another robot: head, neck, upper torso,
lower torso, pelvis, and on each side a shoulder, biceps, triceps, forearm, fist, thigh, knee, shin, ankle and foot,
plus Bulwark's face plate. A part brings its proportions with it: the upper torso sets where the shoulders and neck sit,
the pelvis how wide the hips are, and the legs how tall the robot stands. It still fights like its base fighter, unless it was given other moves in the workshop or Robot Studio.

## Attributions

The coaches, guides and tools behind the game are credited in [ATTRIBUTIONS.md](ATTRIBUTIONS.md), and in the game under **CREDITS** on the title.
