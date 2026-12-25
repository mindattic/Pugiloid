import { defineContract, t } from "@mindattic/electron-bridge/contract";

// What Robot Studio's window asks of its .NET backend. The robot being built, its undo history, the saved files and the
// game's shapes, joints and part swapping live there (the game's own C#, and what its workshop runs on); the camera, the selected slot, the pose shown
// and every animation are the renderer's.
//
// Every position, rotation and normal is already in three.js's right-handed space: Wire.cs flips Z once, so the robot
// faces +Z and its screen-left side stays on the left.

const Slot = t
  .object({
    id: t.string().describe("The slot's name in the game: an anchor such as Bicep0, or Plate."),
    label: t.string().describe("Workshop.LabelOf: Right bicep, Upper torso."),
    group: t.string().describe("The heading it is listed under."),
    job: t.string().describe("What it's for: Power, then speed."),
    twin: t.nullable(t.string()).describe("The same slot on the other side; null when there is none."),
    from: t.array(t.string()).describe("The fighters that have a part for it."),
  })
  .named("SlotInfo");

const Fighter = t
  .object({
    name: t.string(),
    tagline: t.string(),
    parts: t.string().describe("What its parts are like, in a few words."),
    grade: t.string().describe("How hard it is: 4 / 10."),
  })
  .named("FighterInfo");

const Trait = t
  .object({
    id: t.string().describe("Moves, Special, Quirk, or one of the four tempers."),
    label: t.string(),
    job: t.string(),
    temper: t.boolean().describe("Its choices are steps from -2 to 2, not fighters."),
    choices: t.array(
      t
        .object({
          choice: t.string().describe("A fighter's name, or a step."),
          name: t.string(),
          line: t.string().describe("What it does; may be empty."),
          answer: t.string().describe("The defence that answers it; only a special has one."),
        })
        .named("TraitChoice"),
    ),
  })
  .named("TraitInfo");

const TraitState = t
  .object({ trait: t.string(), choice: t.string(), original: t.string().describe("What the base fighter has.") })
  .named("TraitState");

const Readout = t
  .object({
    stats: t.array(t.number()).describe("In the order of studio.catalog's stats; 100 is an all-RIVET robot."),
    difficulty: t.number().describe("1 to 10."),
    grade: t.string(),
    about: t.string().describe("Who on the ladder it is as hard as: LIKE FURNACE."),
  })
  .named("ReadoutInfo");

const Part = t
  .object({
    slot: t.string(),
    from: t.string().describe("The fighter it comes off; its mesh is from + slot in studio.fighter.meshes."),
    order: t.integer().describe("PartSpec.Order: lower parts are assembled first."),
    guard: t.array(t.number()).describe("On guard: position x y z, rotation x y z w, scale x y z."),
    down: t.array(t.number()).describe("Hands down, the same ten numbers."),
  })
  .named("PlacedPart");

const SlotState = t
  .object({
    slot: t.string(),
    from: t.string().describe("The fighter whose part is on; empty when the slot is bare."),
    original: t.string().describe("What the base fighter has there; empty for nothing."),
  })
  .named("SlotState");

const Mesh = t
  .object({
    slot: t.string(),
    triangles: t.integer(),
    positions: t.string().describe("Base64 of little-endian float32 x y z per corner, three corners a triangle, counter-clockwise."),
    outline: t.string().describe("Base64 of float32 x y z per corner: the smoothed normal its outline is pushed along."),
    normals: t.string().describe("Base64 of float32 x y z per triangle."),
    materials: t.string().describe("Base64 of three bytes per triangle: paint, glow, polish."),
  })
  .named("PartMesh");

const SavedRobot = t
  .object({
    file: t.string().describe("Its file name without .json: what open, duplicate and delete take."),
    name: t.string(),
    base: t.string(),
    changed: t.integer().describe("How many slots differ from the base fighter."),
    fights: t.string().describe("How hard it is; empty when it can't be opened."),
    savedAt: t.string().describe("ISO 8601 UTC time."),
    problem: t.nullable(t.string()).describe("Why it can't be opened; null when it can."),
  })
  .named("SavedRobot");

const Said = t
  .object({ ok: t.boolean(), message: t.string().describe("The line to show; what went wrong when ok is false.") })
  .named("Said");

const Nothing = t.object({}).named("Nothing");

export default defineContract({
  name: "ScrapFighterStudio",
  namespace: "ScrapFighter.Studio.Contract",
  methods: {
    "studio.fighter.meshes": {
      params: t.object({ fighter: t.string() }),
      result: t.object({ meshes: t.array(Mesh) }),
      description: "Every part of one fighter. They never change while the Studio runs.",
    },
    "studio.preview": {
      params: t.object({
        fighter: t.nullable(t.string()),
        file: t.nullable(t.string()).describe("A saved robot, instead of a fighter."),
      }),
      result: t.object({ parts: t.array(Part) }),
      description: "How a fighter or a saved robot stands, for its picture. No parts when there is no such robot.",
    },
    "studio.robot.new": {
      params: t.object({ base: t.string().describe("Empty for a random robot.") }),
      result: Said,
      description: "Starts again from a fighter as it stands. Drops unsaved changes: ask first.",
    },
    "studio.robot.open": { params: t.object({ file: t.string() }), result: Said, description: "Drops unsaved changes: ask first." },
    "studio.robot.rename": {
      params: t.object({ name: t.string() }),
      result: Said,
      description: "Refused when the name can't be a file name. Saving then renames the file too.",
    },
    "studio.robot.save": {
      params: t.object({ overwrite: t.boolean().describe("Replace another robot saved under this name.") }),
      result: t.object({ outcome: t.enum(["saved", "exists", "failed"]), message: t.string() }),
      description: "exists: nothing was written; ask, then call again with overwrite.",
    },
    "studio.robot.duplicate": { params: t.object({ file: t.string() }), result: Said, description: "Copies the saved file under a free name." },
    "studio.robot.delete": { params: t.object({ file: t.string() }), result: Said },
    "studio.robot.fight": {
      params: Nothing,
      result: Said,
      description: "Starts the game on the open robot's file. Refused while it has unsaved changes: save first.",
    },
    "studio.part.set": {
      params: t.object({
        slot: t.string(),
        from: t.string().describe("The fighter to take the part off; empty removes it."),
        bothSides: t.boolean().describe("Do the same to the slot's twin."),
      }),
      result: Said,
      description: "One undo step.",
    },
    "studio.part.reset": {
      params: t.object({ slot: t.string(), bothSides: t.boolean() }),
      result: Said,
      description: "Puts the base fighter's own part back.",
    },
    "studio.trait.set": {
      params: t.object({ trait: t.string(), choice: t.string() }),
      result: Said,
      description: "Whose moves, special or quirk it has, or one step of its temper. One undo step.",
    },
    "studio.trait.reset": { params: Nothing, result: Said, description: "Fights like its base again." },
    "studio.try": {
      params: t.object({
        field: t.string().describe("A slot or a trait."),
        choice: t.string(),
        bothSides: t.boolean(),
      }),
      result: t.object({ readout: t.nullable(Readout) }),
      description: "What the robot would come to with one thing changed. Changes nothing.",
    },
    "studio.robot.reassemble": { params: Nothing, result: Said, description: "Puts every original part back." },
    "studio.robot.strip": { params: Nothing, result: Said, description: "Takes every part off." },
    "studio.robot.randomise": { params: Nothing, result: Said, description: "A random fighter's part in every slot, the same on both sides." },
    "studio.history.undo": { params: Nothing, result: Said },
    "studio.history.redo": { params: Nothing, result: Said },
  },
  state: {
    "studio.catalog": t.object({
      fighters: t.array(Fighter),
      groups: t.array(t.string()),
      slots: t.array(Slot).describe("Head to foot, in the order they are listed."),
      traits: t.array(Trait),
      stats: t.array(t.string()),
      longestName: t.integer(),
    }),
    "studio.robot": t.object({
      name: t.string(),
      base: t.string(),
      file: t.nullable(t.string()).describe("The file it was opened from or saved to; null when it was never saved."),
      dirty: t.boolean(),
      slots: t.array(SlotState),
      traits: t.array(TraitState),
      readout: Readout,
      parts: t.array(Part),
      undo: t.nullable(t.string()).describe("What undo would take back."),
      redo: t.nullable(t.string()),
    }),
    "studio.library": t.object({
      folder: t.string(),
      robots: t.array(SavedRobot).describe("Newest first."),
      problem: t.nullable(t.string()),
    }),
    "studio.game": t.object({
      exe: t.nullable(t.string()).describe("The newest build of the game; null when there is none."),
      message: t.string().describe("What to tell the person: where it is, or that it is missing or too old."),
      ready: t.boolean().describe("It is there and knows how to load a robot."),
    }),
  },
  events: {},
});
