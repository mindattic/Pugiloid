using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrapFighter
{
    /// <summary>One separately built piece of a robot.</summary>
    public sealed class PartSpec
    {
        public Anchor Anchor;
        public MetalBuilder Shape;
        public string Tag;
        public int Order;      // assembly order: lower parts snap in first
        public float Length;   // a limb's own length: it lies between two joints and telescopes past this (0 = not a limb)
    }

    /// <summary>A robot's frame sizes, in metres. The rig computes every joint from these each frame.</summary>
    public struct Frame
    {
        public float PelvisY, TorsoLift, Neck, ShoulderW, ShoulderY;
        public float HipW, Stride;     // half the gap between the hips, and how far the lead foot is ahead of the rear
    }

    /// <summary>
    /// One opponent (RSB-T2): its build, its frame and its numbers. What it throws, its special and its quirk are its
    /// Moveset (RSB-T37). All ten are original designs; their stats rise through the ladder so each bout teaches one
    /// thing the next one leans on.
    /// </summary>
    public sealed class RobotDef
    {
        public string Name, Tagline, Tip;
        /// <summary>The fighter whose moves it uses: its own name, which a robot rebuilt from it keeps under its new one.</summary>
        public string Style;
        /// <summary>Whose special and quirk a designed opponent has instead of its Style's (RSB-T46), and how long it waits between specials, 1 = as usual.</summary>
        public string SpecialStyle, QuirkStyle;
        public float SpecialWait = 1f;
        /// <summary>How big its battery is, 1 = as usual.</summary>
        public float ChargeSize = 1f;
        public float Hp = 80f, Damage = 10f;
        public float Windup = 0.7f;                    // seconds a punch is telegraphed
        public float AttackMin = 2f, AttackMax = 3f;   // idle time before the next attack
        public float GuardMin = 1.5f, GuardMax = 3f;   // how long a guard stance is held
        public float HighBias = 0.6f;                  // chance a new stance guards high
        public float AdaptDelay = 1.5f;                // how fast it covers a zone you keep hitting (0 = never)
        public float Feint, Slip, Counter;
        public bool Smart;                             // aims where your guard isn't
        public float PlateHp;                          // Plate: low damage needed to crack the face plate
        /// <summary>How long its openings last, and how many punches it takes through them before it breaks off (RSB-T27).</summary>
        public float OpenTime = 1.2f;
        public int Chain = 4;
        /// <summary>
        /// Late fighters fight back (RSB-T69): how often a gap is bait at first, how often it swings out of a chain, and whether it
        /// remembers how the last chain began.
        /// </summary>
        public float Baits, Breaks;
        public bool Remembers;
        /// <summary>How much the game says about its gaps, or null to go by the ladder (RSB-T68).</summary>
        public PromptLevel? Prompt;
        public Frame Frame;
        public Build Build;
        public int Music;
        public List<PartSpec> Parts = new List<PartSpec>();

        // ---------------------------------------------------------------- building it

        /// <summary>The designs are drawn at a man's size and built this much bigger.</summary>
        public const float Size = 1.12f;
        public const int Anchors = (int)Anchor.Foot1 + 1;
        /// <summary>Each limb's own length in metres, by anchor (0 for anything that isn't a limb).</summary>
        public float[] Lengths = new float[Anchors];
        /// <summary>How big each glove is, 1 = a middleweight's.</summary>
        public float[] FistSize = { 1f, 1f };

        public void Add(Anchor a, int order, Action<MetalBuilder> build, float length = 0f, string tag = null)
        {
            var m = new MetalBuilder();
            build(m);
            m.Grow(Size);
            if (length > 0f) Lengths[(int)a] = length * Size;
            Parts.Add(new PartSpec { Anchor = a, Shape = m, Order = order, Length = length * Size, Tag = tag });
        }

        /// <summary>The whole body from the build, feet first, with a light of its own shape in the chest.</summary>
        public RobotDef Assemble(params float[] core)
        {
            Build b = Build;
            Style = Name;
            FistSize[0] = FistSize[1] = b.Fist * Size;
            Frame.PelvisY *= Size; Frame.TorsoLift *= Size; Frame.Neck *= Size; Frame.ShoulderW *= Size;
            Frame.ShoulderY *= Size; Frame.HipW *= Size; Frame.Stride *= Size;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Add(Anchor.Foot0 + i, 0, m => Chassis.Foot(m, b, side));
                Add(Anchor.Ankle0 + i, 0, m => Chassis.Ankle(m, b, side));
                Add(Anchor.Shin0 + i, 1, m => Chassis.Shin(m, b, side), b.Shin);
                Add(Anchor.Knee0 + i, 1, m => Chassis.Knee(m, b, side));
                Add(Anchor.Thigh0 + i, 2, m => Chassis.Thigh(m, b, side), b.Thigh);
                Add(Anchor.Shoulder0 + i, 5, m => Chassis.Shoulder(m, b, side));
                Add(Anchor.Bicep0 + i, 5, m => Chassis.Bicep(m, b, side), b.Reach);
                Add(Anchor.Tricep0 + i, 5, m => Chassis.Tricep(m, b, side), b.Reach);
                Add(Anchor.Fore0 + i, 6, m => Chassis.Forearm(m, b, side), b.Reach);
                Add(Anchor.Fist0 + i, 7, m => Chassis.Fist(m, b, side));
            }
            Add(Anchor.Pelvis, 2, m => Chassis.Pelvis(m, b));
            Add(Anchor.Waist, 3, m => Chassis.Waist(m, b));
            Add(Anchor.Torso, 3, m => { Chassis.Torso(m, b); Chassis.Core(m, b, core); });
            Add(Anchor.Neck, 4, m => Chassis.Neck(m, b));
            Add(Anchor.Head, 4, m => Chassis.HeadShape(m, b));
            return this;
        }

        /// <summary>The same fighter with no parts on it: its habits, its frame and its limb lengths, ready to be rebuilt.</summary>
        public RobotDef Bare()
        {
            var d = (RobotDef)MemberwiseClone();
            d.Parts = new List<PartSpec>();
            d.Lengths = (float[])Lengths.Clone();
            d.FistSize = (float[])FistSize.Clone();
            return d;
        }

        /// <summary>As Assemble, with the face plate on over the head.</summary>
        public RobotDef AssembleWithPlate(params float[] core)
        {
            Assemble(core);
            Add(Anchor.Head, 8, Chassis.FacePlate, 0f, "plate");
            return this;
        }
    }

    /// <summary>
    /// The ten fighters (RSB-T22, RSB-T38), in ladder order: purpose-built boxing machines on one athletic anatomy (Chassis), told apart across
    /// the ring by their proportions, their shoulders, their paint, the light in the chest and the face.
    /// </summary>
    public static class Roster
    {
        public static readonly RobotDef[] All = { Rivet(), Auroch(), Furnace(), Kestrel(), Stiletto(), Cadence(), Cyclone(), Bulwark(), Vesper(), Sovereign() };

        /// <summary>A fighter's place on the ladder, or -1.</summary>
        public static int IndexOf(string name) => Array.FindIndex(All, d => string.Equals(d.Name, name, StringComparison.OrdinalIgnoreCase));

        static Color32 Paint(byte light, byte polish) => new Color32(light, 0, polish, 255);

        // 1. The honest middleweight: clean lines, open headguard, a round core.
        static RobotDef Rivet() => new RobotDef
        {
            Name = "RIVET", OpenTime = 1.6f, Chain = 4, Tagline = "Gym-built sparring frame", Tip = "Block its jab, then answer down the middle. Follow the marker.",
            Hp = 70, Damage = 9, Windup = 0.8f, AttackMin = 2.3f, AttackMax = 3.5f,
            GuardMin = 2.2f, GuardMax = 3.6f, HighBias = 0.7f, AdaptDelay = 0f,
            Music = 0,
            Frame = new Frame { PelvisY = 0.94f, TorsoLift = 0.43f, Neck = 0.42f, ShoulderW = 0.315f, ShoulderY = 0.15f, HipW = 0.135f, Stride = 0.26f },
            Build = new Build { Head = Head.Contender, Pauldron = 0, Thigh = 0.45f, Shin = 0.45f, Armour = Paint(185, 180), Trim = Paint(225, 235) }
        }.Assemble(0.045f, 0f, 0.032f, 0.032f, 0f, 0.045f, -0.032f, 0.032f, -0.045f, 0f, -0.032f, -0.032f, 0f, -0.045f, 0.032f, -0.032f);

        // 2. The bull: hunched and heavy, horned, all neck and forearms on short legs.
        static RobotDef Auroch() => new RobotDef
        {
            Name = "AUROCH", OpenTime = 1.55f, Chain = 4, Tagline = "Horned stockyard bruiser", Tip = "When it paws the canvas, get your feet out of its way. Hit its head too often and it sees red.",
            Hp = 82, Damage = 9, Windup = 0.78f, AttackMin = 2.0f, AttackMax = 3.0f,
            GuardMin = 2.0f, GuardMax = 3.2f, HighBias = 0.35f, AdaptDelay = 0f, Music = 2,
            Frame = new Frame { PelvisY = 0.84f, TorsoLift = 0.47f, Neck = 0.36f, ShoulderW = 0.43f, ShoulderY = 0.16f, HipW = 0.17f, Stride = 0.34f },
            Build = new Build { Head = Head.Horned, Pauldron = 5, Torso = 1.34f, Arm = 1.38f, Leg = 1.16f, Fist = 1.42f, Thigh = 0.41f, Shin = 0.4f, Reach = 0.35f,
                                Armour = Paint(120, 190), Trim = Paint(205, 230) }
        }.Assemble(-0.085f, 0.055f, -0.04f, 0.022f, 0f, 0.032f, 0.04f, 0.022f, 0.085f, 0.055f, 0.045f, -0.012f, 0f, -0.06f, -0.045f, -0.012f);

        // 3. The brawler: a barrel of dark plate with fire showing through the grille and twin exhausts.
        static RobotDef Furnace() => new RobotDef
        {
            Name = "FURNACE", OpenTime = 1.45f, Chain = 5, Tagline = "Blast-cored body puncher", Tip = "Duck its hooks and it swings itself open. It drops its guard when it vents.",
            Hp = 90, Damage = 10, Windup = 0.68f, AttackMin = 1.9f, AttackMax = 3.0f,
            GuardMin = 1.8f, GuardMax = 3.0f, HighBias = 0.3f, AdaptDelay = 1.6f,
            Music = 1,
            Frame = new Frame { PelvisY = 0.84f, TorsoLift = 0.45f, Neck = 0.4f, ShoulderW = 0.4f, ShoulderY = 0.14f, HipW = 0.17f, Stride = 0.24f },
            Build = new Build { Head = Head.Furnace, Pauldron = 3, Torso = 1.28f, Arm = 1.25f, Leg = 1.2f, Fist = 1.3f, Thigh = 0.4f, Shin = 0.4f, Reach = 0.34f,
                                Armour = Paint(140, 160), Trim = Paint(175, 210) }
        }.Assemble(0.07f, 0.03f, 0.05f, 0.012f, 0.03f, -0.045f, -0.03f, -0.045f, -0.05f, 0.012f, -0.07f, 0.03f);

        // 4. The hunter: small and light on long legs, feathers standing off its shoulders, a beak for a face.
        static RobotDef Kestrel() => new RobotDef
        {
            Name = "KESTREL", OpenTime = 1.35f, Chain = 4, Tagline = "Winged hit-and-run flyer", Tip = "It strikes and flies back out. Duck its dive, and swing when it stops to show off.",
            Hp = 85, Damage = 12.5f, Windup = 0.6f, AttackMin = 1.8f, AttackMax = 2.6f,
            GuardMin = 1.2f, GuardMax = 2.2f, HighBias = 0.6f, AdaptDelay = 1.4f, Slip = 0.1f, Music = 0,
            Frame = new Frame { PelvisY = 1.0f, TorsoLift = 0.4f, Neck = 0.41f, ShoulderW = 0.28f, ShoulderY = 0.15f, HipW = 0.115f, Stride = 0.36f },
            Build = new Build { Head = Head.Raptor, Pauldron = 6, Torso = 0.86f, Arm = 0.82f, Leg = 0.84f, Fist = 0.9f, Thigh = 0.48f, Shin = 0.51f, Reach = 0.36f,
                                Armour = Paint(205, 210), Trim = Paint(120, 220) }
        }.Assemble(-0.09f, 0.062f, 0f, 0.018f, 0.09f, 0.062f, 0.03f, -0.012f, 0f, -0.07f, -0.03f, -0.012f);

        // 5. The out-fighter: long, narrow and bright, all edges, with a crest raked back off the brow.
        static RobotDef Stiletto() => new RobotDef
        {
            Name = "STILETTO", OpenTime = 1.25f, Chain = 4, Tagline = "Long-range precision striker", Tip = "It sways off cold punches. Slip its jab and hook over the arm.",
            Hp = 95, Damage = 8.5f, Windup = 0.52f, AttackMin = 1.6f, AttackMax = 2.6f,
            GuardMin = 0.9f, GuardMax = 1.8f, HighBias = 0.55f, AdaptDelay = 0.9f, Slip = 0.22f,
            Music = 2,
            Frame = new Frame { PelvisY = 1.06f, TorsoLift = 0.44f, Neck = 0.43f, ShoulderW = 0.285f, ShoulderY = 0.16f, HipW = 0.12f, Stride = 0.32f },
            Build = new Build { Head = Head.Blade, Pauldron = 2, Torso = 0.88f, Arm = 0.84f, Leg = 0.86f, Fist = 0.92f, Thigh = 0.52f, Shin = 0.52f, Reach = 0.39f,
                                Armour = Paint(225, 235), Trim = Paint(150, 220) }
        }.Assemble(0.014f, 0.06f, 0.03f, 0f, 0f, -0.085f, -0.03f, 0f, -0.014f, 0.06f, 0f, 0.03f);

        // 6. The timekeeper: tall and square-shouldered, weights stacked on its shoulders, a tuning fork for a helmet.
        static RobotDef Cadence() => new RobotDef
        {
            Name = "CADENCE", OpenTime = 1.25f, Chain = 5, Tagline = "Clockwork tempo fighter", Tip = "It punches to a beat you can count. A perfect block knocks it out of time.",
            Hp = 98, Damage = 11, Windup = 0.52f, AttackMin = 1.9f, AttackMax = 1.9f,
            GuardMin = 1.9f, GuardMax = 1.9f, HighBias = 0.5f, AdaptDelay = 1.2f, Baits = 0.08f, Breaks = 0.16f, Music = 1,
            Frame = new Frame { PelvisY = 1.03f, TorsoLift = 0.46f, Neck = 0.43f, ShoulderW = 0.345f, ShoulderY = 0.17f, HipW = 0.14f, Stride = 0.22f },
            Build = new Build { Head = Head.Fork, Pauldron = 7, Torso = 1.02f, Arm = 0.98f, Leg = 0.98f, Fist = 1.05f, Thigh = 0.5f, Shin = 0.5f, Reach = 0.355f,
                                Armour = Paint(165, 250), Trim = Paint(235, 240) }
        }.Assemble(-0.02f, 0.075f, 0.02f, 0.075f, 0.05f, -0.06f, -0.05f, -0.06f);

        // 7. The combination puncher: rounded racing shells, turbines in the shoulders, fists that never stop circling.
        static RobotDef Cyclone() => new RobotDef
        {
            Name = "CYCLONE", OpenTime = 1.15f, Chain = 5, Tagline = "Turbine-shouldered speed machine", Tip = "Its circling fists throw three at a time, and some swings are feints.",
            Hp = 100, Damage = 10.5f, Windup = 0.56f, AttackMin = 1.4f, AttackMax = 2.4f,
            GuardMin = 1.2f, GuardMax = 2.2f, HighBias = 0.5f, AdaptDelay = 1.1f, Feint = 0.2f, Baits = 0.2f, Breaks = 0.18f,
            Music = 0,
            Frame = new Frame { PelvisY = 0.95f, TorsoLift = 0.42f, Neck = 0.42f, ShoulderW = 0.32f, ShoulderY = 0.15f, HipW = 0.13f, Stride = 0.3f },
            Build = new Build { Head = Head.Racer, Pauldron = 3, Torso = 0.98f, Arm = 0.95f, Leg = 0.95f, Fist = 1f, Thigh = 0.46f, Shin = 0.46f, Reach = 0.34f,
                                Armour = Paint(215, 255), Trim = Paint(110, 200) }
        }.Assemble(0.06f, 0.05f, 0.022f, -0.05f, -0.022f, -0.05f, -0.06f, 0.05f, -0.03f, 0.05f, 0f, -0.012f, 0.03f, 0.05f);

        // 8. The siege heavyweight: slabs of dark armour and a chrome face plate that has to be cracked off.
        static RobotDef Bulwark() => new RobotDef
        {
            Name = "BULWARK", OpenTime = 1.35f, Chain = 6, Tagline = "Siege-plated super heavyweight", Tip = "Its face plate shrugs off head shots. Crack it off with body blows first.",
            Hp = 125, Damage = 10, Windup = 0.82f, AttackMin = 2.0f, AttackMax = 3.2f,
            GuardMin = 1.6f, GuardMax = 2.8f, HighBias = 0.25f, AdaptDelay = 1.3f, PlateHp = 14, Breaks = 0.14f,
            Music = 2,
            Frame = new Frame { PelvisY = 0.95f, TorsoLift = 0.52f, Neck = 0.42f, ShoulderW = 0.48f, ShoulderY = 0.17f, HipW = 0.2f, Stride = 0.24f },
            Build = new Build { Head = Head.Siege, Pauldron = 1, Torso = 1.5f, Arm = 1.5f, Leg = 1.42f, Fist = 1.5f, Thigh = 0.46f, Shin = 0.45f, Reach = 0.38f,
                                Armour = Paint(150, 140), Trim = Paint(110, 160) }
        }.AssembleWithPlate(0.075f, 0.018f, 0.06f, -0.018f, -0.06f, -0.018f, -0.075f, 0.018f);

        // 9. The ambusher: near-black and hooded, plates hung off its shoulders like a cloak, and almost no light on it.
        static RobotDef Vesper() => new RobotDef
        {
            Name = "VESPER", OpenTime = 1.15f, Chain = 5, Tagline = "Hooded counter-puncher", Tip = "It goes for the hand you threw last. When its lights go out, keep your hands still.",
            Hp = 118, Damage = 12.5f, Windup = 0.5f, AttackMin = 1.7f, AttackMax = 2.5f,
            GuardMin = 1.1f, GuardMax = 2.0f, HighBias = 0.55f, AdaptDelay = 0.8f, Slip = 0.14f, Counter = 0.4f, Baits = 0.22f, Breaks = 0.16f, Remembers = true, Music = 1,
            Frame = new Frame { PelvisY = 1.05f, TorsoLift = 0.45f, Neck = 0.43f, ShoulderW = 0.325f, ShoulderY = 0.165f, HipW = 0.13f, Stride = 0.3f },
            Build = new Build { Head = Head.Cowl, Pauldron = 8, Torso = 0.98f, Arm = 0.96f, Leg = 0.94f, Fist = 1.08f, Thigh = 0.52f, Shin = 0.5f, Reach = 0.38f,
                                Armour = Paint(92, 235), Trim = Paint(135, 255) }
        }.Assemble(0f, 0.09f, 0.014f, 0.014f, 0.05f, 0f, 0.014f, -0.014f, 0f, -0.09f, -0.014f, -0.014f, -0.05f, 0f, -0.014f, 0.014f);

        // 10. The champion: tiered shoulders, a crown of blades, and the brightest armour in the building.
        static RobotDef Sovereign() => new RobotDef
        {
            Name = "SOVEREIGN", OpenTime = 1.05f, Chain = 5, Tagline = "Reigning champion, undefeated", Tip = "It feints, it slips, and it punishes a blocked swing. Make it miss, then rush.",
            Hp = 140, Damage = 11, Windup = 0.46f, AttackMin = 1.1f, AttackMax = 2.0f,
            GuardMin = 0.9f, GuardMax = 1.8f, HighBias = 0.5f, AdaptDelay = 0.6f, Feint = 0.18f, Slip = 0.12f, Counter = 0.45f, Baits = 0.22f, Breaks = 0.2f, Remembers = true,
            Smart = true, Music = 4,
            Frame = new Frame { PelvisY = 1.02f, TorsoLift = 0.47f, Neck = 0.44f, ShoulderW = 0.375f, ShoulderY = 0.17f, HipW = 0.15f, Stride = 0.3f },
            Build = new Build { Head = Head.Crown, Pauldron = 4, Torso = 1.14f, Arm = 1.1f, Leg = 1.05f, Fist = 1.15f, Thigh = 0.5f, Shin = 0.49f, Reach = 0.37f,
                                Armour = Paint(130, 240), Trim = Paint(250, 255) }
        }.Assemble(0.065f, 0.045f, 0.03f, 0.01f, 0f, -0.075f, -0.03f, 0.01f, -0.065f, 0.045f, 0f, 0.02f);
    }
}
