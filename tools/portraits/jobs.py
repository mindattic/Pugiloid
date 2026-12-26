"""
The story's pictures (RSB-T94), as Midjourney jobs: a film still of each person for when they speak, and one of each place.

    python tools/portraits/jobs.py OUT
    cd ..\\Auto.MidjourneyNav; python -m automjnav batch OUT\\jobs.json --out OUT --relax
    python tools/portraits/red.py OUT           (after writing the picks in picks.json)
"""
import json, os, sys
LOOK = ("photograph, 1970s science fiction film, inside an old generation ship, worn hand-me-down clothes, lit only by a red emergency lamp, "
        "deep black shadows, strong key light on the face, monochrome red and black, 35mm grain, naturalistic, full frame --ar 5:2 --style raw --no letterbox, black bars, neon tubes, wounds, blood, text")
FACE = "medium close-up, head and shoulders, centred, eyes near the top third, dark out-of-focus steel corridor behind, "
PEOPLE = {
    "Clerk": "a scrupulous woman of 58, court clerk, silver-streaked black hair pinned up, small round spectacles, high buttoned collar and a chain of office made from washers",
    "Bettany": "a lean woman of 71, retired boxer and trainer, white hair in a tight bun, healed crooked boxer's nose, unmarked skin, long scarf round her neck, dry unsentimental look",
    "Ossian": "a gentle bearded man of 34, scrapyard mechanic, knitted cap, goggles pushed up, patched overalls, slight smile",
    "Wren": "a bright serious 12 year old Black girl, natural hair in two high puffs, oversized buttoned coat with the collar up, holding a battered water bucket",
    "WrenGrown": "a confident Black woman of 30, natural hair in two high puffs, buttoned captain's coat with the collar up, faint smile, daylight-bright window glow",
    "Dov": "an eager friendly young man of 19, foundry apprentice, sticking-out ears, soot on his cheek, too-large leather apron, nervous grin",
    "Thole": "a broad sturdy woman of 52, cattle herder, weathered face, wide felt hat, heavy waxed coat, patient and slow to anger",
    "Dray": "a tired heavy man of 45, furnace master, shaved head, grey stubble, burn-scarred leather apron, bags under his eyes",
    "Vantongeren": "a vain amused woman of 27, ace pilot, sharp cheekbones, swept-back hair, flight jacket with a tall fur collar, one eyebrow raised",
    "Mostyn": "a courteous slim man of 49, surgeon, neat moustache, high white collared tunic, apologetic kind eyes",
    "Lisk": "a precise severe woman of 63, archivist, cropped grey hair, thin face, dark high-necked dress, pencil behind her ear",
    "Jory": "a wiry cocky man of 31, spin hand, wild curly dark hair, big grin, grease-stained vest and braces, thick leather wristband",
    "Bram": "a wiry sulky man of 31, spin hand, wild curly dark hair, scowling, buttoned-up work shirt, arms folded",
    "Vey": "an immovable huge man of 57, keeper of stores, bald, thick grey walrus moustache, tight waistcoat, ring of keys, ledger under his arm",
    "Sunniva": "a guarded woman of 40, watch officer, dark hair cut short, plain dark uniform with a high collar, strong nose, tired steady eyes",
    "Abara": "a decent cornered Nigerian man of 44, captain, close-cropped hair greying at the temples, dark naval greatcoat, heavy with responsibility",
    "Sharie": "an elegant resolute woman of 29, weaver, long braids wrapped in a patterned woven shawl, woven wedding sash over a plain dress",
}
PLACES = {
    "Well": "wide shot of a boxing ring at the bottom of a huge drained cylindrical water tank, tiers of benches rising round it full of shadowed people in silhouette, a ring of red emergency lamps high above, one hulking scrap-metal boxing robot in the far corner",
    "WellEmpty": "wide shot of a boxing ring at the bottom of a huge drained cylindrical water tank, empty benches rising round it, one red emergency lamp burning, nobody there",
    "Corner": "view from a stool in the corner of a boxing ring, ropes in the foreground, a water bucket and a towel, a packed shadowed crowd beyond the ropes",
    "Shop": "cluttered robot repair workshop in a ship's hold, a battered boxing robot built from kitchen machines sitting on a bench, hanging tools, shelves of labelled parts, one lamp",
    "Gallery": "a council chamber in an old spaceship, two curved tiers of high desks with shadowed councillors in silhouette, tall narrow window of stars behind them",
    "Window": "a huge round porthole in a ship's corridor looking out on stars, eleven other long spaceships in the distance, one bright star in the middle, an empty steel bench beneath it",
    "Burn": "close-up of a thin paper file burning in the open top of a big old iron ship's lamp, pages curling, an old hand letting go of it, empty dark arena benches behind",
    "Hatch": "inside a small landing craft, folded seats and hanging straps, a wide ramp opening onto blinding daylight and an unknown horizon",
}
# The house at the Well: people to cut out one by one (crowd.py).
CROWD = ("full length photograph, straight on at eye level, wide gaps between them, everyone separate, plain pure white seamless studio background, flat even light, "
         "worn 1970s science fiction work clothes, overalls, shawls, caps, all ages of adults and every background, black and white --ar 5:2 --style raw --no shadows, text, furniture")
CROWDS = {
    "CrowdSit": "seven different spectators sitting side by side on plain low boxes facing the camera, hands on knees or folded, watching something, ",
    "CrowdUp": "seven different spectators standing side by side facing the camera, cheering wildly, mouths open, both arms thrown up in the air, ",
    # Twice as many faces, some to stand in the pit, and a picture for each thing a heavy hit does to them (RSB-T153).
    "CrowdSitB": "seven very different spectators sitting side by side on plain low boxes facing the camera, most of them women, young and old, Black, South Asian, East Asian and white, headscarves, braids, bald heads, welding aprons, patched cardigans, watching something, ",
    "CrowdUpB": "seven very different spectators standing side by side facing the camera, most of them women, young and old, Black, South Asian, East Asian and white, headscarves, braids, bald heads, welding aprons, patched cardigans, cheering wildly, mouths open, both arms thrown up in the air, ",
    "CrowdStand": "seven very different spectators, men and women, young and old, Black, South Asian, East Asian and white, standing side by side facing the camera, arms folded or hands in pockets, watching something closely, ",
    "CrowdWince": "seven very different spectators, men and women, young and old, Black, South Asian, East Asian and white, standing side by side facing the camera, recoiling in shock, wincing, hands over their mouths or on their heads, ",
    "CrowdJeer": "seven very different spectators, men and women, young and old, Black, South Asian, East Asian and white, standing side by side facing the camera, leaning forward and jeering, shouting angrily, one shaking a fist, one with hands cupped round the mouth, ",
}
jobs = [dict(key=k, label=k, prompt=FACE + v + ", " + LOOK) for k, v in PEOPLE.items()] + [dict(key="Place" + k, label=k, prompt=v + ", " + LOOK.replace("strong key light on the face, ", "")) for k, v in PLACES.items()] + [dict(key=k, label=k, prompt=v + CROWD) for k, v in CROWDS.items()]
# Twins: Bram is Jory's picked still, made to scowl.
TWIN = "the same man with the same face and the same curly hair, now sulking and scowling, mouth closed, in a dark work shirt buttoned to the neck, arms folded, " + LOOK
if __name__ == "__main__":
    os.makedirs(sys.argv[1], exist_ok=True)
    json.dump(jobs, open(os.path.join(sys.argv[1], "jobs.json"), "w", encoding="utf-8"), indent=1)
    picks = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "picks.json"))) if len(sys.argv) > 2 else None
    if picks:       # python jobs.py OUT twin
        jory = os.path.join(sys.argv[1], f"Jory{picks['Jory']['n']}.png")
        jobs[:] = [j for j in jobs if j["key"] != "Bram"] + [dict(key="Bram", label="Bram", prompt=TWIN, edit=jory, reference=jory)]
        json.dump(jobs, open(os.path.join(sys.argv[1], "twin.json"), "w", encoding="utf-8"), indent=1)
    print(len(jobs), "jobs")
