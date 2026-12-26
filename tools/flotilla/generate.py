"""
The crossing, year by year (RSB-T87, RSB-T90): everyone who has ever lived aboard the Tau Ceti Expedition, from one seed.

    python tools/flotilla/generate.py

Writes  Data/Prose/scrapjockey.universe.json          the universe, for `prose --universe-import`
        Assets/Resources/Flotilla/flotilla.json       the ships and the hundred, for the game
        docs/flotilla.md                              the ships, crews, hundred, gangs and riots, to read
        docs/design/flotilla-roll/data.js             everyone, dead and alive, for the page beside it

There's no cold sleep. Children are held to parents in their thirties and forties, so a crossing of 240 years is seven generations and not
ten, and in year 120 Generation 1 are ancient, 2 are middle-aged, 3 are coming of age and 4 are at school. Same seed, same people.
"""
import collections, json, math, os, random, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import names as N

SEED, NOW, PEOPLE = 9120, 120, 11300
FAMILY = {0: 4.7, 1: 5.0, 2: 5.0, 3: 6.2, 4: 5}      # how large a family a couple of each generation is let hope for; most have fewer
if '-family' in sys.argv: FAMILY.update(enumerate(map(float, sys.argv[sys.argv.index('-family') + 1].split(','))))     # to try other sizes
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
R = random.Random(SEED)
WARDEAD, WAR0, WAR1 = 2112, 77, 79
WORDS = ["", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve"]
WET, DRY = {9, 3, 7}, {10, 11, 8, 5, 4, 2}       # who had the tap, and who hadn't; the rest tried to stay out of it


def arc(n): return "Arc " + WORDS[n]


class P:
    __slots__ = ("i sex first mid last born died how arc home gen ma pa kids mate wed canon job crew post moves matters grudge gang status why notes past raised bio cur plan orphan title rec stable".split())

    def __init__(s, i, sex, born, a, gen, ma=None, pa=None):
        s.i, s.sex, s.born, s.arc, s.home, s.gen, s.ma, s.pa = i, sex, born, a, a, gen, ma, pa
        s.died = s.how = s.mate = s.wed = s.canon = s.job = s.post = s.gang = s.why = s.title = s.bio = None
        s.kids, s.moves, s.matters, s.grudge, s.notes, s.past = [], [], [], [], [], []
        s.crew, s.status, s.plan, s.raised, s.stable = False, "aboard", 0, a, False
        s.first = s.mid = s.last = s.rec = s.cur = s.orphan = None

    @property
    def name(s): return s.canon[0] if s.canon else f"{s.first} {s.last}"
    @property
    def full(s): return s.canon[0] if s.canon else f"{s.first} {s.mid} {s.last}"

    def age(s, y=NOW): return y - s.born
    def alive(s, y=NOW): return s.died is None or s.died > y


people, byid, used = [], {}, set()


def first(sex): return R.choice(N.EITHER) if R.random() < 0.09 or sex == "x" else R.choice(N.FEMALE if sex == "f" else N.MALE)
def sexed():
    r = R.random()
    return "x" if r < 0.012 else "f" if r < 0.506 else "m"


def christen(p, last):
    """A first name and a middle one, often a grandparent's; nobody aboard has ever had quite the same three names."""
    taken = {k.first for q in (p.ma, p.pa) if q for k in q.kids}
    old = [q.first for g in (p.ma, p.pa) if g for q in (g, g.ma, g.pa) if q]
    for _ in range(200):
        p.first, p.last = first(p.sex), last
        p.mid = R.choice(old) if old and R.random() < 0.4 else first(p.sex)
        if p.mid != p.first and p.first not in taken and (p.first, p.mid, p.last) not in used and p.name not in CANON_NAMES: break
    used.add((p.first, p.mid, p.last))


CANON_NAMES = {c[0] for c in N.CANON}
# surnames the story needs, on the ships it needs them on
HOUSES = {"Roake": 9, "Pell": 9, "Adeyemi": 9, "Strand": 9, "Quillon": 9, "Kessany": 7, "Thole": 4, "Dray": 7, "Vantongeren": 5, "Mostyn": 2, "Lisk": 6, "Escott": 3, "Vey": 10,
          "Abara": 1, "Antoine": 11, "Desseray": 11, "Prewitt": 5, "Sung": 5, "Orr": 6}


def add(sex, born, a, gen, ma=None, pa=None):
    p = P(len(people), sex, born, a, gen, ma, pa)
    people.append(p); byid[p.i] = p
    return p


def surname(ma, pa):
    a, b = ma.last, (pa.last if pa else ma.last)
    if a != b and "-" not in a + b and R.random() < 0.04: return f"{a}-{b}"
    return a if R.random() < 0.5 else b


def born(y, ma, pa, sex=None, last=None):
    c = add(sex or sexed(), y, ma.arc, 1 + max(ma.gen, pa.gen if pa else ma.gen), ma, pa)
    christen(c, last or surname(ma, pa))
    ma.kids.append(c)
    if pa: pa.kids.append(c)
    return c


def die(p, y, how):
    p.died, p.how = y, how
    living[p.arc].discard(p.i)


def risk(age):
    """The chance of dying at an age: kinder than Earth's while young, and the same as ever at the end."""
    return min(1.0, 0.0006 + 0.00003 * math.exp(age * 0.092))


living = {a: set() for a in range(1, 13)}


def here(a, y, lo, hi): return [byid[i] for i in sorted(living[a]) if lo <= byid[i].age(y) <= hi]
def everyone(): return [byid[i] for a in range(1, 13) for i in sorted(living[a])]


# ------------------------------------------------------------------ year 0
for a in range(1, 13):
    must = [h for h, w in HOUSES.items() if w == a]
    for k in range(500):
        age = R.randint(16, 30) if R.random() < 0.9 else R.randint(31, 50)
        p = add(sexed(), -age, a, 0)
        christen(p, must[k % len(must)] if must and k < 6 * len(must) else R.choice(N.SURNAMES))
        living[a].add(p.i)

captains = {a: [] for a in range(1, 13)}
log = []                    # transfers: (year, person, from, to, reason, signer, refusal or None)
tension = collections.Counter()
canon_by_year = collections.defaultdict(list)
for c in N.CANON: canon_by_year[c[2]].append(c)
canon = {}


def marry(y, p, q):
    p.mate, q.mate, p.wed, q.wed = q, p, y, y
    if p.arc != q.arc:
        mover, stay = (p, q) if R.random() < 0.5 and not p.stable else (q, p)
        if mover.stable: mover, stay = stay, mover
        if not mover.stable: move(y, mover, stay.arc, "to marry", True)
    per = FAMILY[max(p.gen, q.gen)]
    n = 0
    while n < 7 and R.random() < per / 7 * 1.0: n += 1
    p.plan = q.plan = max(n, 1)


def move(y, p, to, reason, asked):
    signer = captains[to][-1][1] if captains[to] else None
    ok = asked and reason == "to marry"
    refusal = None
    if not ok:
        refuse = 0.34
        if y >= 79 and (p.arc == 9 or to == 9): refuse = 0.97 if y < 84 else 0.55
        if (p.arc in WET) != (to in WET) and y >= 79: refuse += 0.12
        if R.random() < refuse:
            why = [r for r in N.REFUSALS if y > WAR1 or "War" not in r]
            refusal = R.choice(why)
    log.append((y, p, p.arc, to, reason, signer, refusal))
    p.moves.append(log[-1])
    if refusal:
        tension[tuple(sorted((p.arc, to)))] += 1
        if signer and signer is not p and R.random() < 0.3: p.grudge.append((y, signer, f"refusing a transfer to {arc(to)} ({refusal})"))
    else:
        living[p.arc].discard(p.i); living[to].add(p.i); p.arc = to
    return refusal is None


def riot(y, r):
    _, name, a, dead, hurt, _ = r
    crowd = here(a, y, 15, 70)
    R.shuffle(crowd)
    crowd = [p for p in crowd if not p.canon]
    for p in crowd[:dead]: die(p, y, f"in {the(name)}")
    for p in crowd[dead:dead + hurt]: p.notes.append((y, f"Was hurt in {the(name)}, in year {y}."))
    for p in crowd[dead + hurt:dead + hurt * 3]: p.notes.append((y, f"Was in {the(name)} and came out of it with somebody else's hat." if R.random() < 0.08 else f"Was in {the(name)}, in year {y}."))


def the(n): return n[0].lower() + n[1:] if n.startswith("The ") else n


def war(y):
    """Nineteen months across three calendar years. Everyone who could stand was put on a door."""
    share = {77: 620, 78: 1080, 79: WARDEAD - 1700}[y]
    pool = [p for p in everyone() if p.age(y) >= 15 and not p.canon]
    w = [(3.0 if p.arc in WET else 1.7 if p.arc in DRY else 0.7) * (1.6 if p.age(y) < 45 else 0.7) for p in pool]
    gone = set()
    while len(gone) < share:
        p = R.choices(pool, w)[0]
        if p.i not in gone: gone.add(p.i); die(p, y, "in the War")


for y in range(1, NOW + 1):
    # who dies
    for p in everyone():
        if not p.canon and R.random() < risk(p.age(y)): die(p, y, "")
    if y in (77, 78, 79): war(y)
    for r in N.RIOTS:
        if r[0] == y: riot(y, r)
    for a in range(1, 13):
        cap = captains[a][-1] if captains[a] else None
        if cap is None or not cap[1].alive(y) or cap[1].age(y) > 74 or cap[1].arc != a:
            pick = [p for p in here(a, y, 27 if y < 25 else 40, 60) if not p.canon and not p.stable] or here(a, y, 30, 74)
            p = R.choice(pick); p.stable = True
            captains[a].append((y, p))
    # who marries: people within a few years of each other, mostly on the same ship
    for a in range(1, 13):
        free = [p for p in here(a, y, 20, 46) if p.mate is None or not p.mate.alive(y)]
        men, women = [p for p in free if p.sex != "f"], [p for p in free if p.sex == "f"]
        for w in women:
            if w.canon or R.random() > 0.34: continue
            pool = men
            if R.random() < 0.14 and not 77 <= y <= 82:
                b = R.randint(1, 12)
                pool = [p for p in here(b, y, 20, 46) if p.sex != "f" and (p.mate is None or not p.mate.alive(y))]
            fit = [m for m in pool if abs(m.born - w.born) <= 6 and m.gen == w.gen and not m.canon and m.alive(y) and (m.mate is None or not m.mate.alive(y)) and m.arc == (a if pool is men else m.arc)
                   and not (m.ma and m.ma is w.ma) and not (m.pa and m.pa is w.pa)]
            if fit: marry(y, w, R.choice(fit))
    # who is born
    babies = []
    if y >= 10:
        for p in everyone():
            if p.sex != "f" or p.canon or p.mate is None or not p.mate.alive(y) or len(p.kids) >= p.plan: continue
            age = p.age(y)
            lo, hi = (26, 46) if p.gen == 0 else (32, 44)
            if not lo <= age <= hi or p.gen >= 4: continue
            if 77 <= y <= 79 and R.random() < 0.6: continue
            if p.kids and y - p.kids[-1].born < 2: continue
            left = hi - age + 1
            if R.random() < min(0.9, (p.plan - len(p.kids)) / left * 1.35): babies.append(p)
    for w in babies:
        c = born(y, w, w.mate); living[c.arc].add(c.i)
        if R.random() < 0.011:
            t = born(y, w, w.mate); living[t.arc].add(t.i)
    # the people the story needs
    twins = {}
    for c in canon_by_year[y]:
        nm, sex, by, a, job, bio = c
        last = nm.split()[-1]
        if nm == "Sunniva Roake": ma, pa = canon["Bettany Roake"], None
        elif last in twins: ma, pa = twins[last]
        else:
            pool = [p for p in here(a, y, 27, 46) if p.sex == "f" and not p.canon and p.mate and p.mate.alive(y) and p.mate.arc == a and not p.mate.canon and not p.stable and not p.mate.stable
                    and (1 if by < 60 else 2) == max(p.gen, p.mate.gen) if by < 74 or max(p.gen, p.mate.gen) == 2] \
                or [p for p in here(a, y, 25, 48) if p.sex == "f" and not p.canon and p.mate and p.mate.alive(y) and not p.mate.canon]
            pool = [p for p in pool if not any(k.canon for k in p.kids)]
            ma = R.choice(pool); pa = ma.mate
            for q, l in zip((ma, pa), (last.split("-") * 2)[:2]):
                # the family is told by its name: whoever married into it took it
                if q.last != l:
                    q.notes.append((q.wed or y, f"Born a {q.last}; signed the manifest as {l} from year {q.wed or y}.")); q.last = l
            for k in ma.kids: k.last = last
        ch = add(sex, y, a, 1 + max(ma.gen, pa.gen if pa else ma.gen), ma, pa)
        ch.first, ch.last, ch.mid = nm.split()[0], last, ""
        ch.canon, ch.stable, ch.home = c, True, a
        ma.kids.append(ch); living[a].add(ch.i); canon[nm] = ch
        if pa: pa.kids.append(ch)
        twins[last] = (ma, pa)
    # who asks to leave
    if not 77 <= y <= 79:
        for p in everyone():
            if p.stable or p.age(y) < 18 or p.age(y) > 72 or R.random() > (0.013 if y > 4 else 0.004): continue
            to = R.choice([b for b in range(1, 13) if b != p.arc])
            r = R.choice([q for q in N.REASONS if q != "to marry" and (q != "to look after a grandchild" or p.age(y) > 58)])
            kids = [k for k in p.kids if k.alive(y) and k.age(y) < 18 and not k.canon]
            if move(y, p, to, r, False):
                m = p.mate
                if m and m.alive(y) and not m.stable and m.arc != to: move(y, m, to, "to marry", True); m.moves[-1] = m.moves[-1][:4] + ("to stay with the family",) + m.moves[-1][5:]
                for k in kids: living[k.arc].discard(k.i); living[to].add(k.i); k.arc = to

if '-years' in sys.argv:
    for y in range(0, NOW + 1, 8):
        l = [p for p in people if p.born <= y and p.alive(y)]
        print(y, len(l), dict(sorted(collections.Counter(p.gen for p in l).items())))
if '-family' in sys.argv: sys.exit()
# exactly as many as the story says: the last two years' cradles give or take the difference
alive = everyone()
while len(alive) > PEOPLE:
    c = R.choice([p for p in alive if p.born >= NOW - 6 and not p.canon and not p.kids])
    living[c.arc].discard(c.i); alive.remove(c); c.died, c.how = -999, "never"
    for q in (c.ma, c.pa):
        if q: q.kids.remove(c)
while len(alive) < PEOPLE:
    w = R.choice([p for p in alive if p.sex == "f" and not p.canon and p.mate and p.mate.alive() and 30 <= p.age() <= 45 and (not p.kids or p.kids[-1].born < NOW - 1) and p.gen < 4])
    c = born(NOW, w, w.mate); living[c.arc].add(c.i); alive.append(c)
people = [p for p in people if p.died != -999]
alive = [p for p in people if p.alive()]
assert len(alive) == PEOPLE and not any(p.gen == 0 for p in alive)
assert sum(p.how == "in the War" for p in people) == WARDEAD

# ------------------------------------------------------------------ what they do
for p in alive:
    if p.canon: p.job = p.canon[4]
    a = p.age()
    if a < 5: p.job = p.job or "at home"
    elif a < 16: p.job = p.job or "at school"
    elif not p.canon:
        p.crew = R.random() < 0.2 and a < 66
        own = N.SHIPS[p.arc][1 + 1]
        p.job = R.choice(N.CREW_JOBS) if p.crew else R.choice(own) if R.random() < 0.5 else R.choice(N.EVERY_SHIP)
        if a > 74: p.job = "retired " + p.job

bridge = {}
for a in range(1, 13):
    seat = {"CAPTAIN": captains[a][-1][1]}
    for c in canon.values():
        if c.arc == a and c.canon[4] in N.BRIDGE + ["CAPTAIN-ELECT"]: seat[c.canon[4]] = c
    taken = set(p.i for p in seat.values())
    for post in N.BRIDGE:
        if post in seat: continue
        p = R.choice([q for q in here(a, NOW, 30 if post != "FIRST OFFICER" else 40, 68) if q.i not in taken and not q.canon])
        seat[post] = p; taken.add(p.i)
    bridge[a] = [(post, seat[post]) for post in ["CAPTAIN", "CAPTAIN-ELECT"] + N.BRIDGE[1:] if post in seat]
    for post, p in bridge[a]: p.post, p.crew, p.job = post, True, post.lower()

# ------------------------------------------------------------------ gangs, the brig, the missing
gangs = []
for k, (name, year, arcs, trade, said, foes) in enumerate(N.GANGS):
    young = name == "Corridor Fourteen"
    pool = [p for a in arcs for p in here(a, NOW, 13 if young else 18, 19 if young else 72) if not p.canon and not p.post and p.gang is None]
    crew = R.sample(pool, min(len(pool), R.randint(24, 46)))
    for p in crew: p.gang = k
    boss = max(crew, key=lambda p: (p.age() if not young else -abs(p.age() - 19)) + R.random() * 9)
    gangs.append(dict(name=name, year=year, arcs=arcs, trade=trade, said=said, foes=foes, crew=crew, boss=boss))
    if k in (1, 6):
        for p in crew: tension[tuple(sorted((p.arc, 9)))] += 0 if p.arc == 9 else 1
grown = [p for p in alive if p.age() >= 18 and not p.canon and not p.post]
jailed = R.sample([p for p in grown if p.gang is not None], 26) + R.sample([p for p in grown if p.gang is None and p.age() < 65], 17)
for p in jailed: p.status, p.why = "in the brig", R.choice(N.BRIG)
lostones = R.sample([p for p in grown if p.status == "aboard"], 7)
for p in lostones: p.status, p.why = "unaccounted for", R.choice(["Signed for breakfast in year 119 and hasn't been seen since.", "Went to look at a noise in the ducts of Arc Eight. The noise has stopped.", "On every ship's manifest, and on none of them.",
                                                   "Collects a ration every week by post. Nobody has seen who collects the post.", "Walked into a lock on the inside and wasn't in it when it opened. The Watch is keeping the file open."])

# ------------------------------------------------------------------ the matters, and the jockeys who fought them
strength, career, records = {}, {}, collections.defaultdict(lambda: [0, 0])
for s, nm, rank, since, keeps, line in N.CANON_JOCKEYS:
    career[canon[nm].i] = (since, NOW); strength[canon[nm].i] = 2.6 - rank * 0.034
ninety = R.sample([p for p in alive if 19 <= p.age() <= 61 and not p.canon and not p.post and p.status == "aboard" and p.gang is None], 90)
for p in ninety:
    career[p.i] = (max(80, p.born + 18 + R.randint(0, max(1, min(20, p.age() - 18)))), NOW); strength[p.i] = R.gauss(0, 1)
for y in range(80, 118):     # the ones who have hung their gloves up
    for _ in range(3 if y < 100 else 2):
        c = [p for p in people if p.alive(y) and 19 <= p.age(y) <= 48 and not p.canon and p.i not in career]
        p = R.choice(c)
        career[p.i] = (y, min(y + R.randint(3, 16), (p.died or NOW + 1) - 1, 119)); strength[p.i] = R.gauss(-0.2, 1)
grownups = {}
stroud = R.choice([p for p in people if p.home == 10 and p.gen in (1, 2) and p.alive(79) and p.age(79) in range(24, 45) and p.died and 95 < p.died < 118 and p.sex == "m"])
stroud.notes.append((79, "Drove for the other eleven ships in the first duel, in year 79, and won it. Never drove again, and never would say why."))
canon["Bettany Roake"].notes.append((79, ""))
matters = [dict(n=1, y=79, a=canon["Bettany Roake"], b=stroud, subject="the pump, and the War", won=False, ja=canon["Bettany Roake"], jb=stroud)]
span = [80 + int(41 * (k / 1905) ** 0.92) for k in range(1905)]
for k, y in enumerate(span):
    y = min(y, NOW)
    ring = [byid[i] for i, (s, e) in career.items() if s <= y <= e and byid[i].alive(y)]
    ja, jb = R.sample(ring, 2) if len(ring) >= 2 else (ring + ring)[:2]
    if canon["Dov Kessany"] in (ja, jb):
        ring.remove(canon["Dov Kessany"]); ja, jb = R.sample(ring, 2)
    for _ in range(50):
        if y not in grownups: grownups[y] = [p for p in people if p.born < y - 15 and p.alive(y)]
        a = R.choice(grownups[y])
        near = [q for q in (R.choice(grownups[y]) for _ in range(12)) if q is not a]
        b = min(near, key=lambda q: (q.arc != a.arc) + R.random())
        if not a.canon and not b.canon and a.mate is not b: break
    subject = R.choice(N.SUBJECTS)
    if subject.startswith("a wedding"): subject = "the date of a wedding"
    won = R.random() < 1 / (1 + math.exp(strength[jb.i] - strength[ja.i]))
    records[ja.i][0 if won else 1] += 1; records[jb.i][1 if won else 0] += 1
    m = dict(n=k + 2, y=y, a=a, b=b, subject=subject, won=won, ja=ja, jb=jb)
    matters.append(m)
    a.matters.append(m); b.matters.append(m)
    loser, winner = (b, a) if won else (a, b)
    if R.random() < 0.55: loser.grudge.append((y, winner, subject))
    if a.arc != b.arc: tension[tuple(sorted((a.arc, b.arc)))] += 1
assert len(matters) == 1906

fixed = {rank: canon[nm] for s, nm, rank, *_ in N.CANON_JOCKEYS}
rest = sorted(ninety, key=lambda p: -(strength[p.i] + (records[p.i][0] - records[p.i][1]) * 0.16))
assert len(N.SCRAPPERS) >= 90 and len(set(N.SCRAPPERS)) == len(N.SCRAPPERS), len(N.SCRAPPERS)
machine = R.sample(N.SCRAPPERS, 90)
hundred, it = [], iter(rest)
for rank in range(1, 101):
    if rank in fixed:
        s, nm, _, since, keeps, line = next(c for c in N.CANON_JOCKEYS if c[2] == rank)
        p = canon[nm]
    else:
        p = next(it); s = machine.pop(); since = career[p.i][0]
        keeps = R.choice(["FOR HIRE", "KEPT BY " + arc(p.arc).upper(), "KEPT BY " + arc(p.arc).upper(), "FOR THE FAMILY"])
        line = f"{s.capitalize() if ' ' not in s else s.title()} is built from {R.choice(N.MADE_OF)}. {R.choice(N.MANNER)}"
    w, l = records[p.i]
    p.rec = dict(rank=rank, scrapper=s, keeps=keeps, line=line, since=since, won=w, lost=l)
    hundred.append(p)

# ------------------------------------------------------------------ the biographies
NUM = ["no", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine"]
ORD = ["first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth"]
def an(w): return ("an " if w[0].lower() in "aeiou" else "a ") + w
def pron(p): return {"f": ("she", "her", "her"), "m": ("he", "him", "his"), "x": ("they", "them", "their")}[p.sex]


def elders(p, depth=4):
    """Everyone a person comes from, nearest first."""
    out, row = [], [p]
    for _ in range(depth):
        row = [q for r in row for q in (r.ma, r.pa) if q]
        out += row
    return out


def earth(p):
    """How near this person ever got to somebody who had lived on Earth."""
    knew = [(min(q.died or NOW, NOW) - p.born, q) for q in elders(p) if q.gen == 0]
    knew = [k for k in knew if k[0] > 0]
    r = random.Random(p.i * 7 + 1)
    thing = r.choice(N.EARTH)
    if p.gen == 1: return f"Both parents came from Earth. Can still tell you about {thing}, the way it was told at bedtime."
    if knew:
        years, q = max(knew, key=lambda k: k[0])
        kin = "grandparent" if q in elders(p, 2) else "great-grandparent"
        if years >= 5: return f"Had {an(kin)} from Earth until the age of {years}: {q.name}, who used to talk about {thing}."
        return f"Was held once by {an(kin)} from Earth, {q.name}, and doesn't remember it."
    return "Never met anyone who had lived on Earth." if p.gen == 3 else "Has never met anyone who had met anyone from Earth." if p.gen == 4 and not any(q.gen == 1 and q.alive(p.born + 4) for q in elders(p)) else "Never met anyone from Earth, but knows somebody ancient who did."


def cap(s): return s[0].upper() + s[1:]


def write(p):
    r, a = random.Random(p.i * 13 + 5), p.age()
    she, her, hers = pron(p)
    are = "are" if she == "they" else "is"
    out = []
    kin = [k for k in (p.ma.kids if p.ma else [])]
    order = kin.index(p) if p in kin else 0
    s = f"Born in year {p.born} on {arc(p.home)}, the {N.SHIPS[p.home][0]}"
    if p.ma:
        s += f", {'only child' if len(kin) == 1 else ORD[min(order, 7)] + ' of ' + NUM[min(len(kin), 9)] + ' children'} of {p.ma.name}" + (f" and {p.pa.name}" if p.pa else "")
    out.append(s + ".")
    if a >= 4: out.append(earth(p))
    if p.canon: out.append(p.canon[5])
    if p.born <= 66:
        dead = [q for q in [p.ma, p.pa] + kin if q and q is not p and q.how == "in the War"]
        if len(dead) == 1: out.append(f"Lost {'a parent' if dead[0] in (p.ma, p.pa) else 'a sister' if dead[0].sex == 'f' else 'a brother' if dead[0].sex == 'm' else 'one of the family'}, {dead[0].first}, in the War.")
        elif dead: out.append(f"Lost {NUM[min(9, len(dead))]} of the family in the War.")
        elif not p.canon: out.append(r.choice([f"Was {79 - p.born} when the War ended and remembers exactly where.", "Held a door in the War, and won't say which side of it.", "Carried messages in the War.", "Spent the War in a corridor with forty other people and one book."]))
    if not p.canon and a >= 16:
        if p.post: out.append(f"{cap(p.post.lower())} of {arc(p.arc)}.")
        elif p.job.startswith("retired"): out.append(f"Was {an(p.job[8:])} for {r.randint(28, 50)} years.")
        else: out.append(r.choice([f"Works as {an(p.job)}.", f"{cap(an(p.job))} on {arc(p.arc)}."]))
    elif not p.canon and a >= 5: out.append(r.choice(["At school, and against it.", "At school. Good at sums.", "At school. Asks when Turnover is, daily.", "At school. Wants to be a Scrap Jockey.", "At school. Bites.", "At school, and has a friend on another ship."]))
    if p.rec and not p.canon:
        k = p.rec
        out.append(f"Scrap Jockey since year {k['since']}, and number {k['rank']} in the flotilla: {k['won']} won, {k['lost']} lost, in the Scrapper {k['scrapper']}. {k['line']}")
    if p.mate:
        out.append(f"Married {p.mate.name} in year {p.wed}" + ("." if p.mate.alive() else f", who died in year {p.mate.died}{' ' + p.mate.how if p.mate.how else ''}."))
    ks = [k for k in p.kids]
    if ks and not p.canon: out.append(f"{cap(NUM[min(9, len(ks))])} {'child' if len(ks) == 1 else 'children'}: {', '.join(k.first for k in ks)}.")
    asked = [m for m in p.moves if m[4] not in ("to marry", "to stay with the family")]
    for y, _, frm, to, why, signer, no in asked[-2:]:
        out.append(f"Asked to move to {arc(to)} in year {y}, {why}, and " + (f"was refused: {no}." if no else "went."))
    for m in [m for m in p.matters][-2:]:
        mine = m["a"] is p; other = m["b"] if mine else m["a"]
        out.append(f"{'Took' if mine else 'Was taken by'} {other.name} to the Well in year {m['y']} over {m['subject']}, and {'won' if m['won'] == mine else 'lost'}." if mine else f"Was taken to the Well by {other.name} in year {m['y']} over {m['subject']}, and {'won' if m['won'] == mine else 'lost'}.")
    g = [g for g in p.grudge if g[1].alive() and g[1] is not p]
    if g:
        y, q, over = g[-1]
        out.append(r.choice([f"Hasn't spoken to {q.name} since year {y}, over {over}.", f"Crosses the corridor to avoid {q.name}: year {y}, {over}.", f"Bad blood with {q.name} over {over}."]))
    if p.gang is not None:
        G = gangs[p.gang]
        out.append(f"Runs {the(G['name'])}." if G["boss"] is p else r.choice([f"Does the odd favour for {the(G['name'])}.", f"Is in {the(G['name'])}, and thinks nobody knows.", f"Carries for {the(G['name'])}."]))
    note = [t for y, t in p.notes if t]
    out += note[-2:]
    if p.status == "in the brig": out.append(f"In the brig on Arc One, for {p.why}.")
    if p.status == "unaccounted for": out.append(p.why)
    if not p.canon and a >= 6 and (r.random() < 0.75 or len(out) < 6): out.append(r.choice(N.HABITS))
    return " ".join(out)


for p in alive: p.bio = write(p)
for (nm, y, said), a in zip(N.ANNOUNCERS, (9, 1, 2, 7, 10, 4, 12, 8, 6, 3, 5, 11)):     # one from each ship
    p = max((q for q in alive if q.name == nm and q.arc == a), key=lambda q: q.age())
    p.title = "announcer"; p.bio += f" One of the twelve announcers at the Well since year {y}. {said}"

# ------------------------------------------------------------------ writing it down
slugs = collections.Counter()
def slug(t): return re.sub(r"[^a-z0-9]+", "-", t.lower()).strip("-")
ids = {}
for p in alive:
    s = slug(p.full); slugs[s] += 1
    ids[p.i] = s if slugs[s] == 1 else f"{s}-{p.born}-{p.i}"
assert len(set(ids.values())) == len(ids)
def ref(p): return dict(name=p.full, gen=p.gen, born=p.born, **({} if p.alive() else dict(died=p.died)), **({"id": ids[p.i]} if p.i in ids else {}))
def ship_id(a): return f"arc-{WORDS[a].lower()}"
def gang_id(k): return slug(gangs[k]["name"])


def quarrel(a):
    (x, y), n = max(((k, v) for k, v in tension.items() if a in k), key=lambda kv: kv[1])
    b = y if x == a else x
    no = sum(1 for m in log if m[6] and {m[2], m[3]} == {a, b}); m2 = sum(1 for m in matters[1:] if {m["a"].arc, m["b"].arc} == {a, b})
    return b, f"Bad blood with {arc(b)}: {no} transfers refused between them, and {m2} matters taken to the Well."


ents = []
def ent(id, type, name, summary, details=None, rel=None, tags=None):
    e = dict(id=id, type=type, name=name, summary=summary)
    if details: e["details"] = details
    if rel: e["relations"] = [dict(to=t, kind=k) for t, k in rel]
    e["tags"] = tags or []
    ents.append(e)


gens = collections.Counter(p.gen for p in alive); crewn = sum(p.crew for p in alive)
CONCEPTS = [
    ("tau-ceti-expedition", "organization", "The Tau Ceti Expedition", f"Twelve ships, each called an arc, crossing 11.9 light years to Tau Ceti in 240 years, slower than light all the way. It is year 120, the halfway point. {PEOPLE:,} people live aboard: {crewn:,} crew and {PEOPLE - crewn:,} on the manifest as passengers, though nobody alive ever boarded. Formally the Tau Ceti Expedition. Everybody says the Flotilla."),
    ("the-flotilla", "concept", "The Flotilla", "What people aboard call the Tau Ceti Expedition: a small fleet. Older people also call the whole of it the Long Patience, after its first ship."),
    ("scrapper", "concept", "Scrapper", "A boxing machine built only from what the Flotilla has thrown away, driven by one jockey from a cradle. Nothing the ships still need may go into one, so everybody can read where it came from. A Scrapper doesn't think; the person driving it does. It's tuned as a boxer is trained: for power, speed, toughness, stamina, agility and recovery, and its jockey pays for every dent. Older people say scrap fighter."),
    ("scrap-jockey", "concept", "Scrap Jockey", "The person who builds a Scrapper, mends it, drives it and gets hit in it, so that the people with the quarrel don't. Part gladiator, part mechanic, part pilot, and hired: half the fee before, half after. Needn't like the client or think them right. Shakes hands, win or lose; that's law. The best hundred are ranked, and everyone can recite the first ten."),
    ("no-cold-sleep", "rule", "Nobody sleeps through it", "There is no cold sleep and never was. Nobody can wait the crossing out, or wait each other out: everyone is awake, in the same few corridors, for the whole of everyone else's life. A quarrel left alone lasts as long as the people do. That is why there was a War, why there is an Accord, and why there are Scrappers."),
    ("the-generations", "concept", "The generations", f"Generation 0 boarded, and are all dead. Generation 1 were born aboard to people from Earth and had it first hand; they are ninety and over now, and there are {gens[1]} of them. Generation 2, {gens[2]:,} of them, are middle-aged and older, and had Earth from grandparents. Generation 3, {gens[3]:,}, are coming of age, and most never met anyone who had stood on it. Generation 4, {gens[4]:,}, are babies and schoolchildren. Berths are finite, so children are held to parents in their thirties and forties."),
    ("the-quiet-years", "event", "The Quiet Years", "Years 30 to 41. The ships were as full as they could be, and no child was let be born. People who were small just after it remember being the only ones their size."),
    ("the-war", "event", "The War", f"Years 77 to 79: nineteen months, {WARDEAD:,} dead. It started over a water tap on Arc Nine and became a civil war between the ships. Doors of solid plate were welded into the corridors so that the ships could shut each other out. Nobody has closed one since, and nobody has dared take one down."),
    ("the-accord", "rule", "The Accord", "Year 79, and the oldest rule there is now. No one may settle a quarrel with their own hands. Each side sends one jockey in one Scrapper, and the two fight. The loser's side accepts it, that day, in public. Any quarrel at all may be brought, because the War began with something that size."),
    ("the-first-duel", "event", "The first duel", f"Year 79. Bettany Roake for Arc Nine, which had the pump, against {stroud.name} for the other eleven ships. {stroud.first} {stroud.last} won, the pump was shared, and the War ended that night. What only a sealed file says: Roake was ahead, and lowered her guard on purpose, because if Nine had won the War would have gone on."),
    ("a-matter", "concept", "A matter", "A quarrel brought to the Well. The Clerk reads both claims aloud in plain words, and says what it's a fight for. 1,906 have been read so far, and ten are on the docket before Turnover."),
    ("the-purse", "concept", "The purse", "What a jockey is paid, in scrap, win or lose: more to win, and more the further up the board it is. It goes on repairs first, then on tuning."),
    ("side-bets", "concept", "The slate", "Side bets on a duel, chalked up by the side door of the Well: three uppercuts inside a minute, down in the first, never off your feet. A jockey may bet on their own fists. The Clerk doesn't see it."),
    ("war-doors", "artifact", "The war doors", "Solid plate, welded across the corridors in the War. They weigh more than the corridors do."),
    ("turnover", "event", "Turnover", "The day, at the halfway point, when the engines go out for the first time in 120 years, all twelve ships turn round together, and the second half of the crossing is spent slowing down. The last seventy days before it are when the story is set."),
    ("the-well", "location", "The Well", "A drained water tank in Arc Nine where every matter is fought, under its old emergency lamps, which are red. Tiers of benches run round the inside of the tank. A quarrel over soup draws a few dozen; a ship's future fills every seat."),
    ("the-brig", "location", "The brig", f"A corridor on Arc One with doors that lock from the outside. {len(jailed)} people are in it."),
    ("the-transfer-office", "organization", "The Transfer Office", f"Arc One. Nobody changes ships without a form, and the captain of the ship they're going to may refuse it. {len(log):,} have been filed since launch and {sum(1 for m in log if m[6]):,} refused. More bad blood starts here than anywhere."),
]
for id, t, nm, s in CONCEPTS: ent(id, t, nm, s, tags=["canon", "lore"], rel=[(ship_id(9), "located-in")] if id == "the-well" else [(ship_id(1), "located-in")] if id in ("the-brig", "the-transfer-office") else None)

ships_out = []
for a in range(1, 13):
    crowd = [p for p in alive if p.arc == a]; b, q = quarrel(a); nm, known, _ = N.SHIPS[a]
    side = "had the tap in the War" if a in WET else "went without in the War" if a in DRY else "tried to stay out of the War"
    row = dict(arc=a, people=len(crowd), crew=sum(p.crew for p in crowd), name=nm, known=known, quarrel=q, bridge=[dict(post=post, name=p.name, age=p.age(), gen=p.gen) for post, p in bridge[a]])
    ships_out.append(row)
    ent(ship_id(a), "location", f"{arc(a)}, the {nm}", f"{known}. {len(crowd):,} aboard, {row['crew']} of them crew. {cap(arc(a))} {side}. {q}",
        dict(ship=nm, arc=a, people=len(crowd), crew=row["crew"], bridge=[dict(post=post.title(), **ref(p)) for post, p in bridge[a]], captains=[dict(since=y, **ref(p)) for y, p in captains[a]]),
        [("tau-ceti-expedition", "part-of"), (ship_id(b), "bad-blood-with")] + [(ids[p.i], "commanded-by" if post == "CAPTAIN" else "crewed-by") for post, p in bridge[a]], ["ship"])
for k, G in enumerate(gangs):
    ent(gang_id(k), "faction", G["name"], f"A gang, since year {G['year']}. Works {' and '.join(arc(a) for a in G['arcs'])}. Trade: {G['trade']}. {G['said']} Run by {G['boss'].name}. About {len(G['crew'])} people.",
        dict(founded=G["year"], trade=G["trade"], members=len(G["crew"]), leader=ref(G["boss"])), [(ship_id(a), "operates-in") for a in G["arcs"]] + [(gang_id(f), "enemy-of") for f in G["foes"]] + [(ids[G["boss"].i], "led-by")], ["gang", "smuggling"])
for y, nm, a, dead, hurt, what in N.RIOTS:
    ent(slug(nm), "event", nm, f"Riot, year {y}, {arc(a)}. {what} {cap(NUM[dead]) if dead < 10 else dead} dead, {hurt} hurt.", dict(year=y, dead=[p.full for p in people if p.how == f"in {the(nm)}"], hurt=hurt), [(ship_id(a), "located-in")], ["riot"])
for p in alive:
    d = dict(generation=p.gen, born=p.born, age=p.age(), ship=arc(p.arc), birthplace=arc(p.home), berth="crew" if p.crew else "passenger", occupation=p.job, status=p.status, biography=p.bio,
             family=dict(parents=[ref(q) for q in (p.ma, p.pa) if q], grandparents=[ref(q) for g in (p.ma, p.pa) if g for q in (g.ma, g.pa) if q],
                         siblings=[ref(q) for q in (p.ma.kids if p.ma else []) if q is not p], spouse=ref(p.mate) if p.mate else None, children=[ref(k) for k in p.kids]))
    if p.moves: d["transfers"] = [dict(year=y, frm=arc(f), to=arc(t), reason=w, decision="refused: " + no if no else "granted", signedBy=s.full if s else "") for y, _, f, t, w, s, no in p.moves]
    if p.matters: d["matters"] = [dict(number=m["n"], year=m["y"], over=m["subject"], against=(m["b"] if m["a"] is p else m["a"]).full, result="won" if m["won"] == (m["a"] is p) else "lost", jockeys=[m["ja"].name, m["jb"].name]) for m in p.matters]
    if p.grudge: d["badBlood"] = [dict(year=y, **{"with": q.full}, over=o, living=q.alive()) for y, q, o in p.grudge]
    if p.rec: d["jockey"] = p.rec
    rel = [(ship_id(p.arc), "lives-aboard")] + [(ids[q.i], "child-of") for q in (p.ma, p.pa) if q and q.i in ids]
    if p.mate and p.mate.i in ids: rel.append((ids[p.mate.i], "married-to"))
    if p.gang is not None: rel.append((gang_id(p.gang), "member-of"))
    rel += sorted({(ids[q.i], "bad-blood-with") for _, q, _ in p.grudge if q.i in ids and q is not p})
    ent(ids[p.i], "character", p.full, p.bio, d, rel, [f"gen-{p.gen}", ship_id(p.arc)] + (["scrap-jockey", "top-100"] if p.rec else []) + (["bridge-crew"] if p.post else []) + (["announcer"] if p.title else []) + (["canon"] if p.canon else []) + ([slug(p.status)] if p.status != "aboard" else []))
ent("nine", "character", "Nine", "The Scrap Jockey of Arc Nine, for hire, and the anti-hero of the story. Generation 3. Never named or described; people say 'Nine'. Drives ARC-9. Unranked until the soup is settled.", dict(generation=3, ship="Arc Nine"),
    [(ship_id(9), "lives-aboard"), ("bettany-roake", "trained-by")], ["canon", "scrap-jockey", "gen-3"])
have = {e["id"] for e in ents}
assert len(have) == len(ents), [k for k, v in collections.Counter(e["id"] for e in ents).items() if v > 1][:5]
bad = [(e["id"], r["to"]) for e in ents for r in e.get("relations", []) if r["to"] not in have]
assert not bad, bad[:5]

uni = dict(id="scrapjockey", name="Scrap Jockey", tagline="Built from scrap. Nobody bleeds.", era="Year 120 of 240", setting="The Tau Ceti Expedition, twelve sublight ships at the halfway point",
           logline="Aboard a flotilla where nobody can sleep through the crossing or walk away from a quarrel, hired Scrap Jockeys in machines made of rubbish settle everybody else's differences, one against one.",
           rules=["Nothing goes faster than light.", "There is no cold sleep.", "Everyone in Generation 0 is dead.", "Any quarrel may be brought to the Well, and is fought one against one.", "A Scrapper is made only of what nobody needs, and doesn't think.", "Nobody dies in the ring, ever.",
                  "No aliens, no magic, no killer machines.", "Nobody is a villain.", "No person is ever a prize.", "Nine is never named or described."])
def save(path, text):
    path = os.path.join(ROOT, path); os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8", newline="\n") as f: f.write(text)
js = lambda o: json.dumps(o, ensure_ascii=False, separators=(",", ":"))
src = dict(consumer="ScrapJockey.Game", generator="tools/flotilla/generate.py", version="1", seed=SEED)
save("Data/Prose/scrapjockey.universe.json", '{"universe":' + js(uni) + ',\n"source":' + js(src) + ',\n"entities":[\n' + ",\n".join(js(e) for e in ents) + "\n]}\n")
save("Assets/Resources/Flotilla/flotilla.json", js(dict(ships=ships_out, jockeys=[dict(rank=p.rec["rank"], arc=p.arc, age=p.age(), gen=p.gen, won=p.rec["won"], lost=p.rec["lost"], name=p.name, scrapper=p.rec["scrapper"], keeps=p.rec["keeps"], line=p.rec["line"]) for p in hundred])))
idx = {p.i: k for k, p in enumerate(people)}
save("docs/design/flotilla-roll/data.js", "window.ROLL=" + js(dict(ships=ships_out, gangs=[G["name"] for G in gangs], people=[[p.full, p.gen, p.born, p.died or 0, p.arc, p.home, idx[p.ma.i] if p.ma else -1, idx[p.pa.i] if p.pa else -1, idx[p.mate.i] if p.mate else -1,
     p.job or "", p.bio or (("Died in year %d%s." % (p.died, " " + p.how if p.how else ""))), p.rec["rank"] if p.rec else 0, -1 if p.gang is None else p.gang, p.status] for p in people])) + ";\n")

sleepy = sorted([p for p in alive if p.gen == 1], key=lambda p: p.born)
o = ["# The Tau Ceti Expedition", "", "Written by `tools/flotilla/generate.py`; change that and run it again, not this. Everyone aboard, with families and biographies, is in `docs/design/flotilla-roll/index.html` and in the Prose universe `scrapjockey`.", "",
     f"Year {NOW} of 240. **{PEOPLE:,} people on twelve ships: {crewn:,} crew and {PEOPLE - crewn:,} passengers.** {len(people):,} have lived aboard since launch. Nobody sleeps through it: there is no cold sleep.", "",
     "| Generation | Alive | Born in years | Ages |", "|---|---|---|---|", f"| 0 | none | boarded | {sum(p.gen == 0 for p in people):,} set out, and the last died in year {max(p.died for p in people if p.gen == 0)} |"]
for g in range(1, 5):
    b = [p.born for p in alive if p.gen == g]; o.append(f"| {g} | {len(b):,} | {min(b)} to {max(b)} | {NOW - max(b)} to {NOW - min(b)} |")
o += ["", "## The ships and their bridges", ""]
for s in ships_out:
    o += [f"### {arc(s['arc'])}, the *{s['name']}*", "", f"{s['known']}. {s['people']:,} aboard, {s['crew']} crew. {s['quarrel']}", "", "| Post | Name | Age | Gen |", "|---|---|---|---|"] + [f"| {b['post'].title()} | {b['name']} | {b['age']} | {b['gen']} |" for b in s["bridge"]] + [""]
o += ["## The hundred", "", "| # | Scrapper | Jockey | Age | Gen | Ship | Won-lost | Drives |", "|---|---|---|---|---|---|---|---|"] + [f"| {p.rec['rank']} | {p.rec['scrapper']} | {p.name} | {p.age()} | {p.gen} | {arc(p.arc)} | {p.rec['won']}-{p.rec['lost']} | {p.rec['keeps'].title()} |" for p in hundred]
o += ["", "## Gangs and smugglers", "", "| Gang | Since | Ships | Trade | Run by | People |", "|---|---|---|---|---|---|"] + [f"| {G['name']} | {G['year']} | {', '.join(arc(a) for a in G['arcs'])} | {G['trade']} | {G['boss'].name} | {len(G['crew'])} |" for G in gangs]
o += [""] + [f"- **{G['name']}.** {G['said']} At odds with {' and '.join(the(gangs[f]['name']) for f in G['foes'])}." for G in gangs]
o += ["", "## Riots", "", "| Year | Riot | Ship | Dead | Hurt | What happened |", "|---|---|---|---|---|---|"] + [f"| {y} | {nm} | {arc(a)} | {d} | {h} | {w} |" for y, nm, a, d, h, w in N.RIOTS]
o += ["", f"Then the War, years 77 to 79: {WARDEAD:,} dead. Nobody has died in a riot since the Accord.", "", "## Bad blood between ships", "", "| Ships | Transfers refused | Matters between them |", "|---|---|---|"]
for (a, b), _ in sorted(tension.items(), key=lambda kv: (-kv[1], kv[0]))[:12]:
    o.append(f"| {arc(a)} and {arc(b)} | {sum(1 for m in log if m[6] and {m[2], m[3]} == {a, b})} | {sum(1 for m in matters[1:] if {m['a'].arc, m['b'].arc} == {a, b})} |")
o += ["", f"{len(log):,} transfers have been asked for since launch, and {sum(1 for m in log if m[6]):,} refused.", "", "## Seeds for a prequel", "",
      f"- **The first duel, year 79.** Bettany Roake, 30, against {stroud.name}, {stroud.age(79)}, of Arc Ten, who won, knew why, told nobody, and died in year {stroud.died} without having driven again.",
      f"- **The tap.** Arc Nine closed one for repairs in year 76. Eleven people died the same week, and {WARDEAD:,} after them.",
      "- **The Quiet Years, 30 to 41.** Twelve years with no children, and what happened on Arc Two in year 38.",
      f"- **The last ones who were told.** {len(sleepy)} of Generation 1 are left. The oldest is {sleepy[0].name}, {sleepy[0].age()}, of {arc(sleepy[0].arc)}.",
      f"- **The last of Generation 0** died in year {max(p.died for p in people if p.gen == 0)}: {max((p for p in people if p.gen == 0), key=lambda p: p.died).name}, on {arc(max((p for p in people if p.gen == 0), key=lambda p: p.died).arc)}.", ""]
save("docs/flotilla.md", "\n".join(o))
print("ever", len(people), "alive", len(alive), "crew", crewn, "gens", dict(sorted(gens.items())), "transfers", len(log), "entities", len(ents), "relations", sum(len(e.get("relations", [])) for e in ents))
print("ages by gen", {g: (min(p.age() for p in alive if p.gen == g), max(p.age() for p in alive if p.gen == g)) for g in sorted(gens)}, "canon gens", {c.name: c.gen for c in canon.values()})
print("ships", [(s["arc"], s["people"]) for s in ships_out])
