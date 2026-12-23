using System;
using System.Collections.Generic;
using UnityEngine;

namespace ServoBout
{
    /// <summary>Where a part rides. 0 = the screen-left side of the robot, 1 = screen-right.</summary>
    public enum Anchor { Base, Pelvis, Torso, Head, Shoulder0, Shoulder1, Upper0, Upper1, Fore0, Fore1, Fist0, Fist1, Neck }

    public enum AttackKind { Jab, Hook, Upper, Body }

    public enum Special { None, Vent, Plate, Orbit, Slip, Counter }

    /// <summary>One separately built piece of a robot. Segment parts stretch from one joint to the next.</summary>
    public sealed class PartSpec
    {
        public Anchor Anchor;
        public ShapeBuilder Shape;
        public bool Segment;
        public string Tag;
        public int Order;      // assembly order: lower parts snap in first
        public float SegW;     // a segment's thickness, shade and banding, for its limb strip (RSB-T11)
        public int SegShade;
        public bool SegRibbed;
    }

    /// <summary>A robot's frame sizes, in metres. The rig computes every joint from these each frame.</summary>
    public struct Frame
    {
        public float PelvisY, TorsoLift, Neck, ShoulderW, ShoulderY, ArmLen;
        public bool Arms;      // false: fists float free with no arm segments
    }

    /// <summary>
    /// One opponent (RSB-T2): look, frame and fighting habits. All six are original designs; their stats rise
    /// through the ladder so each bout teaches one thing the next one leans on.
    /// </summary>
    public sealed class RobotDef
    {
        public string Name, Tagline, Tip;
        public float Hp = 80f, Damage = 10f;
        public float Windup = 0.7f;                    // seconds a punch is telegraphed
        public float AttackMin = 2f, AttackMax = 3f;   // idle time before the next attack
        public int ComboMax = 1;
        public float ComboChance = 0.4f;
        public float GuardMin = 1.5f, GuardMax = 3f;   // how long a guard stance is held
        public float HighBias = 0.6f;                  // chance a new stance guards high
        public float AdaptDelay = 1.5f;                // how fast it covers a zone you keep hitting (0 = never)
        public float Feint, Slip, Counter;
        public bool Smart;                             // aims where your guard isn't
        public float[] Weights = { 1, 0, 0, 1 };       // Jab, Hook, Upper, Body
        public Special Special;
        public float PlateHp;                          // Plate: low damage needed to crack the face plate
        public Frame Frame;
        public int Music;
        public readonly List<PartSpec> Parts = new List<PartSpec>();

        // ---------------------------------------------------------------- part helpers

        public void Add(Anchor a, Action<ShapeBuilder> build, int order, string tag = null)
        {
            var sb = new ShapeBuilder();
            build(sb);
            Parts.Add(new PartSpec { Anchor = a, Shape = sb, Order = order, Tag = tag });
        }

        /// <summary>A limb segment: a box (or n-sided rod) running from z = 0 to z = 1, stretched to the joint gap.</summary>
        public void Segment(Anchor a, float w, float h, int shade, int order, int sides = 0)
        {
            var sb = new ShapeBuilder();
            if (sides > 0) sb.Prism(new Vector3(0, 0, 0.5f), w * 0.5f, 1f, sides, Quaternion.Euler(90, 0, 0), shade);
            else sb.Box(new Vector3(0, 0, 0.5f), new Vector3(w, h, 1f), shade);
            Parts.Add(new PartSpec { Anchor = a, Shape = sb, Segment = true, Order = order, SegW = w, SegShade = shade, SegRibbed = sides == 6 });
        }

        public void Mirror(Anchor left, Anchor right, Action<ShapeBuilder, float> build, int order, string tag = null)
        {
            Add(left, sb => build(sb, -1f), order, tag);
            Add(right, sb => build(sb, 1f), order, tag);
        }

        public static Anchor Side(Anchor zero, int side) => (Anchor)((int)zero + side);
    }


    /// <summary>
    /// The six fighters (RSB-T2). Each is stacked together from recognisable pieces of monochrome equipment - paint
    /// cans, a car battery, a toolbox, a CRT monitor, an oil drum, a traffic light, a fridge, an amp stack - so the
    /// silhouette reads as a humanoid while every part stays a separate object that can fly apart and lock back on.
    /// </summary>
    public static class Roster
    {
        public static readonly RobotDef[] All = { Rivet(), Kettledrum(), Longshank(), Whirligig(), Bulwark(), Ninefold() };

        // ---------------------------------------------------------------- equipment kit

        static readonly Quaternion AlongZ = Quaternion.Euler(90f, 0f, 0f);   // a prism's axis pointed at the camera
        static readonly Quaternion AlongX = Quaternion.Euler(0f, 0f, 90f);   // a prism's axis lying sideways

        /// <summary>A disc facing the camera (a dial, a lens, a speaker cone, a lamp).</summary>
        static void Disc(ShapeBuilder sb, Vector3 c, float r, float t, int shade, int sides = 12) =>
            sb.Prism(c, r, t, sides, AlongZ, shade);

        static void Ring(ShapeBuilder sb, Vector3 c, float r, int shade, int seg = 12) =>
            sb.Circle(c, Vector3.right, Vector3.up, r, seg, shade);

        /// <summary>A can or drum standing upright, with bright rims and an optional wire handle.</summary>
        static void Can(ShapeBuilder sb, Vector3 c, float r, float h, int shade, bool handle = false)
        {
            sb.Prism(c, r, h, 10, shade);
            sb.Circle(c + Vector3.up * (h * 0.5f - 0.02f), Vector3.right, Vector3.forward, r * 1.05f, 10, 3);
            sb.Circle(c - Vector3.up * (h * 0.5f - 0.02f), Vector3.right, Vector3.forward, r * 1.05f, 10, 2);
            if (!handle) return;
            Vector3 top = c + Vector3.up * h * 0.5f;
            sb.Line(top + new Vector3(-r, 0f, 0f), top + new Vector3(-r * 0.5f, r * 0.7f, 0f), 2);
            sb.Line(top + new Vector3(-r * 0.5f, r * 0.7f, 0f), top + new Vector3(r * 0.5f, r * 0.7f, 0f), 2);
            sb.Line(top + new Vector3(r * 0.5f, r * 0.7f, 0f), top + new Vector3(r, 0f, 0f), 2);
        }

        /// <summary>A toothed gear around the given axis.</summary>
        static void Gear(ShapeBuilder sb, Vector3 c, float r, float t, Quaternion axis, int shade)
        {
            sb.Prism(c, r, t, 10, axis, shade);
            sb.Prism(c, r * 0.35f, t * 1.3f, 6, axis, 3);
            for (int i = 0; i < 10; i++)
            {
                float a = (i + 0.5f) / 10f * Mathf.PI * 2f;
                Vector3 dir = axis * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                sb.Box(c + dir * (r + 0.025f), new Vector3(0.05f, t, 0.055f), axis * Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), shade, 2);
            }
        }

        /// <summary>A tyre on its side or on edge: a fat ring with tread lines across it.</summary>
        static void Tyre(ShapeBuilder sb, Vector3 c, float r, float w, Quaternion axis, int shade)
        {
            sb.Prism(c, r, w, 12, axis, shade, 2);
            sb.Prism(c, r * 0.55f, w * 1.08f, 8, axis, 2, 3);
            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) / 12f * Mathf.PI * 2f;
                Vector3 d = axis * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (r + 0.006f);
                Vector3 h = axis * Vector3.up * w * 0.5f;
                sb.Line(c + d - h, c + d + h, 1);
            }
        }

        /// <summary>A row of small bright knobs or lamps across a panel.</summary>
        static void Knobs(ShapeBuilder sb, Vector3 from, Vector3 step, int n, float r)
        {
            for (int i = 0; i < n; i++) Disc(sb, from + step * i, r, 0.03f, 3, 6);
        }

        // ---------------------------------------------------------------- 1. Rivet: the workshop

        static RobotDef Rivet()
        {
            var d = new RobotDef
            {
                Name = "RIVET", Tagline = "Workshop scrap: toolbox, CRT, car battery", Tip = "It guards one height at a time. Hit the other one.",
                Hp = 70, Damage = 9, Windup = 0.8f, AttackMin = 2.3f, AttackMax = 3.5f, ComboMax = 1, ComboChance = 0f,
                GuardMin = 2.2f, GuardMax = 3.6f, HighBias = 0.7f, AdaptDelay = 0f,
                Weights = new float[] { 1, 0, 0, 0.7f }, Music = 0,
                Frame = new Frame { PelvisY = 0.98f, TorsoLift = 0.47f, Neck = 0.5f, ShoulderW = 0.55f, ShoulderY = 0.2f, ArmLen = 0.4f, Arms = true }
            };
            // Legs: two paint cans stacked on a brick, each side.
            d.Add(Anchor.Base, sb =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    sb.Box(new Vector3(s * 0.22f, 0.06f, -0.04f), new Vector3(0.3f, 0.12f, 0.4f), 2);
                    sb.Line(new Vector3(s * 0.22f - 0.15f, 0.06f, -0.245f), new Vector3(s * 0.22f + 0.15f, 0.06f, -0.245f), 1);
                    Can(sb, new Vector3(s * 0.22f, 0.29f, 0f), 0.13f, 0.33f, 1);
                    Can(sb, new Vector3(s * 0.22f, 0.63f, 0f), 0.13f, 0.33f, 2, true);
                }
            }, 0);
            // Pelvis: a car battery with its two terminals.
            d.Add(Anchor.Pelvis, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.62f, 0.26f, 0.34f), 1);
                sb.Box(new Vector3(0f, 0.14f, 0f), new Vector3(0.6f, 0.03f, 0.32f), 2);
                sb.Prism(new Vector3(-0.2f, 0.18f, 0f), 0.04f, 0.07f, 6, 3);
                sb.Prism(new Vector3(0.2f, 0.18f, 0f), 0.04f, 0.07f, 6, 3);
                sb.Line(new Vector3(0.14f, 0.02f, -0.175f), new Vector3(0.26f, 0.02f, -0.175f), 3);
                sb.Line(new Vector3(0.2f, -0.04f, -0.175f), new Vector3(0.2f, 0.08f, -0.175f), 3);
                sb.Line(new Vector3(-0.26f, 0.02f, -0.175f), new Vector3(-0.14f, 0.02f, -0.175f), 3);
            }, 1);
            // Torso: a steel toolbox - drawers, latches and a carry handle.
            d.Add(Anchor.Torso, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.86f, 0.58f, 0.46f), 1);
                sb.Box(new Vector3(0f, 0.22f, 0f), new Vector3(0.88f, 0.12f, 0.48f), 2);
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.08f - i * 0.13f;
                    sb.Line(new Vector3(-0.4f, y - 0.06f, -0.235f), new Vector3(0.4f, y - 0.06f, -0.235f), 2);
                    sb.Box(new Vector3(0f, y, -0.24f), new Vector3(0.18f, 0.025f, 0.02f), 3);
                }
                sb.Box(new Vector3(-0.32f, 0.2f, -0.25f), new Vector3(0.07f, 0.06f, 0.03f), 3);
                sb.Box(new Vector3(0.32f, 0.2f, -0.25f), new Vector3(0.07f, 0.06f, 0.03f), 3);
                sb.Box(new Vector3(-0.18f, 0.34f, 0f), new Vector3(0.03f, 0.1f, 0.03f), 2);
                sb.Box(new Vector3(0.18f, 0.34f, 0f), new Vector3(0.03f, 0.1f, 0.03f), 2);
                sb.Box(new Vector3(0f, 0.4f, 0f), new Vector3(0.4f, 0.03f, 0.05f), 3);
            }, 2);
            // Neck: a coil spring on a bolt.
            d.Add(Anchor.Neck, sb =>
            {
                sb.Prism(Vector3.zero, 0.025f, 0.2f, 6, 2);
                for (int i = 0; i < 5; i++) sb.Circle(new Vector3(0f, -0.08f + i * 0.04f, 0f), Vector3.right, Vector3.forward, 0.08f, 10, 3);
            }, 3);
            // Head: an old CRT monitor with a face on the screen and rabbit-ear antennas.
            d.Add(Anchor.Head, sb =>
            {
                sb.Box(new Vector3(0f, 0f, -0.06f), new Vector3(0.46f, 0.38f, 0.14f), 1);
                sb.Box(new Vector3(0f, -0.01f, 0.12f), new Vector3(0.32f, 0.28f, 0.24f), 1, 2, 0.8f);
                sb.Box(new Vector3(0f, 0.01f, -0.135f), new Vector3(0.36f, 0.27f, 0.02f), 2, 2);
                sb.Box(new Vector3(-0.08f, 0.05f, -0.15f), new Vector3(0.07f, 0.04f, 0.01f), 3, 3);
                sb.Box(new Vector3(0.08f, 0.05f, -0.15f), new Vector3(0.07f, 0.04f, 0.01f), 3, 3);
                sb.Line(new Vector3(-0.08f, -0.06f, -0.15f), new Vector3(0.08f, -0.06f, -0.15f), 3);
                sb.Box(new Vector3(0.17f, -0.165f, -0.135f), new Vector3(0.05f, 0.025f, 0.02f), 3);
                sb.Line(new Vector3(0f, 0.19f, 0f), new Vector3(-0.16f, 0.44f, 0.04f), 2);
                sb.Line(new Vector3(0f, 0.19f, 0f), new Vector3(0.14f, 0.46f, 0.04f), 2);
                sb.Ball(new Vector3(-0.16f, 0.44f, 0.04f), 0.025f, 3);
                sb.Ball(new Vector3(0.14f, 0.46f, 0.04f), 0.025f, 3);
            }, 3);
            // Shoulders: gears turned sideways.
            d.Mirror(Anchor.Shoulder0, Anchor.Shoulder1, (sb, s) => Gear(sb, new Vector3(s * 0.04f, 0.02f, 0f), 0.13f, 0.12f, AlongX, 2), 4);
            // Arms: flex conduit to a length of pipe.
            d.Segment(Anchor.Upper0, 0.12f, 0.12f, 1, 5, 6); d.Segment(Anchor.Upper1, 0.12f, 0.12f, 1, 5, 6);
            d.Segment(Anchor.Fore0, 0.15f, 0.15f, 2, 6, 8); d.Segment(Anchor.Fore1, 0.15f, 0.15f, 2, 6, 8);
            // Fists: sledgehammer heads.
            d.Mirror(Anchor.Fist0, Anchor.Fist1, (sb, s) =>
            {
                sb.Box(Vector3.zero, new Vector3(0.22f, 0.22f, 0.3f), 2);
                sb.Box(new Vector3(0f, 0f, 0.165f), new Vector3(0.25f, 0.25f, 0.04f), 3);
                sb.Box(new Vector3(0f, 0f, -0.165f), new Vector3(0.25f, 0.25f, 0.04f), 2);
                sb.Box(new Vector3(0f, -0.17f, 0f), new Vector3(0.05f, 0.14f, 0.05f), 1);
            }, 7);
            return d;
        }

        // ---------------------------------------------------------------- 2. Kettledrum: the boiler room

        static RobotDef Kettledrum()
        {
            var d = new RobotDef
            {
                Name = "KETTLEDRUM", Tagline = "Boiler room: oil drum, tyre, pressure cooker", Tip = "Its lid blows when it vents. Swing while the steam is up.",
                Hp = 90, Damage = 11, Windup = 0.68f, AttackMin = 1.9f, AttackMax = 3.0f, ComboMax = 2, ComboChance = 0.35f,
                GuardMin = 1.8f, GuardMax = 3.0f, HighBias = 0.3f, AdaptDelay = 1.6f,
                Weights = new float[] { 0.6f, 1.2f, 0, 0.8f }, Special = Special.Vent, Music = 1,
                Frame = new Frame { PelvisY = 0.82f, TorsoLift = 0.55f, Neck = 0.5f, ShoulderW = 0.64f, ShoulderY = 0.18f, ArmLen = 0.42f, Arms = true }
            };
            // Base: a tyre on edge with a pipe rising out of its hub.
            d.Add(Anchor.Base, sb =>
            {
                Tyre(sb, new Vector3(0f, 0.3f, 0f), 0.3f, 0.2f, AlongX, 1);
                sb.Prism(new Vector3(0f, 0.6f, 0f), 0.07f, 0.4f, 8, 2);
            }, 0);
            // Pelvis: a hubcap.
            d.Add(Anchor.Pelvis, sb =>
            {
                sb.Prism(Vector3.zero, 0.32f, 0.1f, 12, 1);
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f;
                    sb.Line(new Vector3(0f, 0.052f, 0f), new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.3f + Vector3.up * 0.052f, 3);
                }
            }, 1);
            // Torso: a ribbed oil drum with a bung cap and a hazard placard.
            d.Add(Anchor.Torso, sb =>
            {
                sb.Prism(Vector3.zero, 0.5f, 0.76f, 12, 1);
                sb.Prism(new Vector3(0f, 0.2f, 0f), 0.52f, 0.05f, 12, 2);
                sb.Prism(new Vector3(0f, -0.2f, 0f), 0.52f, 0.05f, 12, 2);
                sb.Prism(new Vector3(0.24f, 0.4f, 0.1f), 0.06f, 0.05f, 6, 3);
                sb.Box(new Vector3(0f, 0f, -0.5f), new Vector3(0.22f, 0.22f, 0.02f), Quaternion.Euler(0f, 0f, 45f), 2, 3);
                sb.Line(new Vector3(0f, 0.08f, -0.52f), new Vector3(0f, -0.02f, -0.52f), 3);
                sb.Line(new Vector3(-0.004f, -0.05f, -0.52f), new Vector3(0.004f, -0.05f, -0.52f), 3);
            }, 2);
            // Neck: a pipe flange with its bolt ring.
            d.Add(Anchor.Neck, sb =>
            {
                sb.Prism(Vector3.zero, 0.09f, 0.18f, 10, 1);
                sb.Prism(new Vector3(0f, 0.06f, 0f), 0.14f, 0.04f, 10, 2);
                for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2f; sb.Ball(new Vector3(Mathf.Cos(a) * 0.12f, 0.085f, Mathf.Sin(a) * 0.12f), 0.015f, 3, 0, 2, 4); }
            }, 3);
            // Head: a pressure cooker - pot, locking lid, handle and whistle. The whole thing lifts when it vents.
            d.Add(Anchor.Head, sb =>
            {
                sb.Prism(new Vector3(0f, -0.06f, 0f), 0.3f, 0.2f, 12, 1);
                sb.Prism(new Vector3(0f, 0.06f, 0f), 0.32f, 0.05f, 12, 2, 3, 0.85f);
                sb.Box(new Vector3(0.44f, 0.05f, 0f), new Vector3(0.28f, 0.05f, 0.08f), 2);
                sb.Box(new Vector3(-0.36f, -0.02f, 0f), new Vector3(0.1f, 0.05f, 0.08f), 2);
                sb.Prism(new Vector3(0f, 0.14f, 0f), 0.04f, 0.1f, 6, 3);
                sb.Box(new Vector3(-0.1f, -0.06f, -0.29f), new Vector3(0.08f, 0.05f, 0.03f), 3, 3);
                sb.Box(new Vector3(0.1f, -0.06f, -0.29f), new Vector3(0.08f, 0.05f, 0.03f), 3, 3);
            }, 3, "lid");
            // Shoulders: pressure gauges facing out, needles near the red line.
            d.Mirror(Anchor.Shoulder0, Anchor.Shoulder1, (sb, s) =>
            {
                Disc(sb, new Vector3(s * 0.04f, 0.02f, -0.04f), 0.15f, 0.1f, 2);
                Ring(sb, new Vector3(s * 0.04f, 0.02f, -0.1f), 0.12f, 3);
                sb.Line(new Vector3(s * 0.04f, 0.02f, -0.1f), new Vector3(s * 0.04f + 0.08f, 0.09f, -0.1f), 3);
            }, 4);
            // Arms: braided hose.
            d.Segment(Anchor.Upper0, 0.15f, 0.15f, 1, 5, 6); d.Segment(Anchor.Upper1, 0.15f, 0.15f, 1, 5, 6);
            d.Segment(Anchor.Fore0, 0.18f, 0.18f, 1, 6, 8); d.Segment(Anchor.Fore1, 0.18f, 0.18f, 1, 6, 8);
            // Fists: squat propane tanks with their valve guards forward.
            d.Mirror(Anchor.Fist0, Anchor.Fist1, (sb, s) =>
            {
                sb.Ball(Vector3.zero, 0.17f, 2, 2, 4, 10, new Vector3(1f, 1f, 1.25f));
                sb.Circle(new Vector3(0f, 0f, 0.05f), Vector3.right, Vector3.up, 0.172f, 10, 3);
                sb.Circle(new Vector3(0f, 0f, -0.05f), Vector3.right, Vector3.up, 0.172f, 10, 2);
                sb.Prism(new Vector3(0f, 0f, 0.24f), 0.07f, 0.08f, 6, AlongZ, 3);
            }, 7);
            return d;
        }

        // ---------------------------------------------------------------- 3. Longshank: the street corner

        static RobotDef Longshank()
        {
            var d = new RobotDef
            {
                Name = "LONGSHANK", Tagline = "Street corner: traffic light, road sign, cones", Tip = "Long reach, fast jabs, and it sways off your punches. Counter its uppercut.",
                Hp = 95, Damage = 10, Windup = 0.52f, AttackMin = 1.6f, AttackMax = 2.6f, ComboMax = 2, ComboChance = 0.45f,
                GuardMin = 0.9f, GuardMax = 1.8f, HighBias = 0.55f, AdaptDelay = 0.9f, Slip = 0.22f,
                Weights = new float[] { 1.4f, 0, 0.8f, 0.4f }, Special = Special.Slip, Music = 2,
                Frame = new Frame { PelvisY = 1.15f, TorsoLift = 0.45f, Neck = 0.5f, ShoulderW = 0.44f, ShoulderY = 0.24f, ArmLen = 0.52f, Arms = true }
            };
            // Legs: parking-meter poles standing in traffic cones.
            d.Add(Anchor.Base, sb =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    sb.Box(new Vector3(s * 0.17f, 0.02f, 0f), new Vector3(0.3f, 0.04f, 0.3f), 2);
                    sb.Prism(new Vector3(s * 0.17f, 0.22f, 0f), 0.13f, 0.38f, 8, 1, 3, 0.2f);
                    sb.Circle(new Vector3(s * 0.17f, 0.2f, 0f), Vector3.right, Vector3.forward, 0.085f, 8, 3);
                    sb.Box(new Vector3(s * 0.17f, 0.72f, 0f), new Vector3(0.07f, 0.66f, 0.07f), 2);
                    sb.Box(new Vector3(s * 0.17f, 1.02f, 0f), new Vector3(0.14f, 0.14f, 0.1f), 1, 3, 0.7f);
                }
            }, 0);
            // Pelvis: a striped road barrier.
            d.Add(Anchor.Pelvis, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.46f, 0.14f, 0.06f), 1);
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.2f + i * 0.13f;
                    sb.Line(new Vector3(x, -0.06f, -0.035f), new Vector3(x + 0.07f, 0.06f, -0.035f), 3);
                }
            }, 1);
            // Torso: a diamond road sign on a lamp-post housing.
            d.Add(Anchor.Torso, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.2f, 0.7f, 0.18f), 1, 2, 1.5f);
                sb.Box(new Vector3(0f, 0.02f, -0.12f), new Vector3(0.42f, 0.42f, 0.03f), Quaternion.Euler(0f, 0f, 45f), 2, 3);
                sb.Line(new Vector3(-0.12f, 0.08f, -0.14f), new Vector3(0.12f, 0.08f, -0.14f), 3);
                sb.Line(new Vector3(0f, -0.04f, -0.14f), new Vector3(0f, 0.2f, -0.14f), 3);
            }, 2);
            // Neck: a pole clamp with two bolts.
            d.Add(Anchor.Neck, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.07f, 0.2f, 0.07f), 2);
                sb.Box(new Vector3(0f, 0f, 0f), new Vector3(0.13f, 0.06f, 0.1f), 1);
                sb.Prism(new Vector3(-0.08f, 0f, 0f), 0.015f, 0.04f, 6, AlongX, 3);
                sb.Prism(new Vector3(0.08f, 0f, 0f), 0.015f, 0.04f, 6, AlongX, 3);
            }, 3);
            // Head: a three-lamp traffic signal with hooded visors; the middle lamp is lit.
            d.Add(Anchor.Head, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.2f, 0.5f, 0.18f), 1);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 c = new Vector3(0f, i * 0.155f, -0.095f);
                    Disc(sb, c, 0.06f, 0.02f, i == 0 ? 3 : 1, 8);
                    sb.Line(c + new Vector3(-0.07f, 0.07f, 0f), c + new Vector3(-0.07f, 0.07f, -0.08f), 2);
                    sb.Line(c + new Vector3(0.07f, 0.07f, 0f), c + new Vector3(0.07f, 0.07f, -0.08f), 2);
                    sb.Line(c + new Vector3(-0.07f, 0.07f, -0.08f), c + new Vector3(0.07f, 0.07f, -0.08f), 2);
                }
            }, 3);
            // Shoulders: small cones laid on their sides.
            d.Mirror(Anchor.Shoulder0, Anchor.Shoulder1, (sb, s) =>
                sb.Prism(new Vector3(s * 0.06f, 0.02f, 0f), 0.08f, 0.2f, 8, Quaternion.Euler(0f, 0f, -s * 90f), 2, 3, 0.25f), 4);
            // Arms: scaffold poles.
            d.Segment(Anchor.Upper0, 0.07f, 0.07f, 1, 5, 4); d.Segment(Anchor.Upper1, 0.07f, 0.07f, 1, 5, 4);
            d.Segment(Anchor.Fore0, 0.08f, 0.08f, 2, 6, 4); d.Segment(Anchor.Fore1, 0.08f, 0.08f, 2, 6, 4);
            // Fists: bollard caps with a reflective band.
            d.Mirror(Anchor.Fist0, Anchor.Fist1, (sb, s) =>
            {
                sb.Prism(Vector3.zero, 0.12f, 0.26f, 8, AlongZ, 2, 3, 0.75f);
                sb.Circle(new Vector3(0f, 0f, 0.03f), Vector3.right, Vector3.up, 0.115f, 8, 3);
            }, 7);
            return d;
        }

        // ---------------------------------------------------------------- 4. Whirligig: the office floor

        static RobotDef Whirligig()
        {
            var d = new RobotDef
            {
                Name = "WHIRLIGIG", Tagline = "Office floor: desk fan, washer drum, swivel chair", Tip = "Its floating fists throw three at a time, and some swings are feints.",
                Hp = 100, Damage = 9, Windup = 0.56f, AttackMin = 1.4f, AttackMax = 2.4f, ComboMax = 3, ComboChance = 0.7f,
                GuardMin = 1.2f, GuardMax = 2.2f, HighBias = 0.5f, AdaptDelay = 1.1f, Feint = 0.2f,
                Weights = new float[] { 1, 1, 0, 1 }, Special = Special.Orbit, Music = 0,
                Frame = new Frame { PelvisY = 0.92f, TorsoLift = 0.48f, Neck = 0.52f, ShoulderW = 0.6f, ShoulderY = 0.14f, ArmLen = 0.4f, Arms = false }
            };
            // Base: a swivel-chair star on casters with its gas lift.
            d.Add(Anchor.Base, sb =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = i / 5f * Mathf.PI * 2f + 0.3f;
                    Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    sb.Box(dir * 0.2f + Vector3.up * 0.1f, new Vector3(0.4f, 0.05f, 0.06f), Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), 1, 2);
                    sb.Prism(dir * 0.4f + Vector3.up * 0.04f, 0.04f, 0.05f, 6, AlongX, 2);
                }
                sb.Prism(new Vector3(0f, 0.45f, 0f), 0.05f, 0.7f, 8, 2);
                sb.Prism(new Vector3(0f, 0.22f, 0f), 0.09f, 0.22f, 8, 1);
            }, 0);
            // Pelvis: the seat cushion.
            d.Add(Anchor.Pelvis, sb => sb.Box(Vector3.zero, new Vector3(0.5f, 0.1f, 0.44f), 1, 3, 0.9f), 1);
            // Torso: a washing machine with its round porthole door and control strip.
            d.Add(Anchor.Torso, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.66f, 0.68f, 0.6f), 1);
                sb.Box(new Vector3(0f, 0.28f, -0.305f), new Vector3(0.62f, 0.1f, 0.02f), 2);
                Knobs(sb, new Vector3(-0.22f, 0.28f, -0.32f), new Vector3(0.11f, 0f, 0f), 5, 0.025f);
                Disc(sb, new Vector3(0f, -0.06f, -0.3f), 0.22f, 0.04f, 2, 14);
                Ring(sb, new Vector3(0f, -0.06f, -0.33f), 0.16f, 3, 14);
                Ring(sb, new Vector3(0f, -0.06f, -0.33f), 0.08f, 1, 10);
            }, 2);
            // Neck: the fan's tilt knuckle.
            d.Add(Anchor.Neck, sb =>
            {
                sb.Prism(Vector3.zero, 0.04f, 0.2f, 8, 2);
                sb.Box(new Vector3(0f, 0.07f, 0f), new Vector3(0.14f, 0.06f, 0.08f), 1);
                Disc(sb, new Vector3(0f, 0.07f, -0.05f), 0.035f, 0.02f, 3, 8);
            }, 3);
            // Head: a desk fan - cage rings, a hub and blades behind the guard.
            d.Add(Anchor.Head, sb =>
            {
                sb.Box(new Vector3(0f, 0f, 0.14f), new Vector3(0.14f, 0.14f, 0.16f), 1);
                Disc(sb, new Vector3(0f, 0f, 0.02f), 0.05f, 0.06f, 3, 8);
                for (int i = 0; i < 3; i++)
                {
                    float a = i / 3f * 360f;
                    sb.Box(new Vector3(0f, 0f, 0.0f), new Vector3(0.05f, 0.34f, 0.01f), Quaternion.Euler(0f, 0f, a) * Quaternion.Euler(0f, 18f, 0f), 2, 2);
                }
                Ring(sb, new Vector3(0f, 0f, -0.03f), 0.23f, 3, 16);
                Ring(sb, new Vector3(0f, 0f, -0.03f), 0.15f, 2, 14);
                sb.Circle(new Vector3(0f, 0f, 0.02f), Vector3.up, Vector3.forward, 0.23f, 16, 2);
                sb.Circle(new Vector3(0f, 0f, 0.02f), Vector3.right, Vector3.forward, 0.23f, 16, 2);
            }, 3);
            // Shoulders: three-bladed fan rotors that spin.
            d.Mirror(Anchor.Shoulder0, Anchor.Shoulder1, (sb, s) =>
            {
                Disc(sb, Vector3.zero, 0.05f, 0.08f, 3, 8);
                for (int i = 0; i < 3; i++)
                    sb.Box(Vector3.zero, new Vector3(0.05f, 0.36f, 0.01f), Quaternion.Euler(0f, 0f, i * 120f) * Quaternion.Euler(0f, 20f, 0f), 2, 3);
            }, 4);
            // Fists: shop-vac canisters, floating free, grille forward.
            d.Mirror(Anchor.Fist0, Anchor.Fist1, (sb, s) =>
            {
                sb.Prism(Vector3.zero, 0.15f, 0.28f, 10, AlongZ, 2);
                Ring(sb, new Vector3(0f, 0f, 0.15f), 0.1f, 3, 10);
                Ring(sb, new Vector3(0f, 0f, 0.15f), 0.05f, 3, 8);
                sb.Box(new Vector3(0f, 0.17f, -0.04f), new Vector3(0.04f, 0.05f, 0.16f), 3);
            }, 7);
            return d;
        }

        // ---------------------------------------------------------------- 5. Bulwark: the scrapyard

        static RobotDef Bulwark()
        {
            var d = new RobotDef
            {
                Name = "BULWARK", Tagline = "Scrapyard: fridge, safe door, cinder blocks", Tip = "Its safe-door face shrugs off jabs. Crack it off with body blows first.",
                Hp = 125, Damage = 14, Windup = 0.82f, AttackMin = 2.0f, AttackMax = 3.2f, ComboMax = 1, ComboChance = 0.2f,
                GuardMin = 1.6f, GuardMax = 2.8f, HighBias = 0.25f, AdaptDelay = 1.3f, PlateHp = 14,
                Weights = new float[] { 0.5f, 0.8f, 1.1f, 0.9f }, Special = Special.Plate, Music = 2,
                Frame = new Frame { PelvisY = 0.86f, TorsoLift = 0.6f, Neck = 0.54f, ShoulderW = 0.74f, ShoulderY = 0.24f, ArmLen = 0.44f, Arms = true }
            };
            // Legs: stacked cinder blocks.
            d.Add(Anchor.Base, sb =>
            {
                for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 c = new Vector3(s * 0.3f + (k == 1 ? s * 0.02f : 0f), 0.12f + k * 0.235f, 0f);
                    sb.Box(c, new Vector3(0.34f, 0.22f, 0.32f), k == 1 ? 2 : 1);
                    sb.Line(c + new Vector3(-0.12f, -0.06f, -0.162f), c + new Vector3(-0.12f, 0.06f, -0.162f), 1);
                    sb.Line(c + new Vector3(0.12f, -0.06f, -0.162f), c + new Vector3(0.12f, 0.06f, -0.162f), 1);
                    sb.Line(c + new Vector3(-0.03f, -0.06f, -0.162f), c + new Vector3(-0.03f, 0.06f, -0.162f), 1);
                    sb.Line(c + new Vector3(0.03f, -0.06f, -0.162f), c + new Vector3(0.03f, 0.06f, -0.162f), 1);
                }
            }, 0);
            // Pelvis: a wooden pallet.
            d.Add(Anchor.Pelvis, sb =>
            {
                sb.Box(new Vector3(0f, 0.08f, 0f), new Vector3(0.9f, 0.04f, 0.5f), 2);
                sb.Box(new Vector3(0f, -0.08f, 0f), new Vector3(0.9f, 0.04f, 0.5f), 1);
                for (int i = -1; i <= 1; i++) sb.Box(new Vector3(i * 0.36f, 0f, 0f), new Vector3(0.12f, 0.12f, 0.5f), 1, 2);
            }, 1);
            // Torso: a fridge-freezer - door seam, two handles, a vent grille.
            d.Add(Anchor.Torso, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.96f, 0.86f, 0.62f), 1);
                sb.Line(new Vector3(-0.47f, 0.16f, -0.315f), new Vector3(0.47f, 0.16f, -0.315f), 2);
                sb.Box(new Vector3(0.36f, 0.28f, -0.34f), new Vector3(0.04f, 0.16f, 0.04f), 3);
                sb.Box(new Vector3(0.36f, -0.06f, -0.34f), new Vector3(0.04f, 0.26f, 0.04f), 3);
                for (int i = 0; i < 4; i++)
                    sb.Line(new Vector3(-0.3f, -0.32f + i * 0.03f, -0.315f), new Vector3(0.2f, -0.32f + i * 0.03f, -0.315f), 1);
            }, 2);
            // Neck: a bottle jack, ram up.
            d.Add(Anchor.Neck, sb =>
            {
                sb.Prism(new Vector3(0f, -0.04f, 0f), 0.11f, 0.12f, 8, 1);
                sb.Prism(new Vector3(0f, 0.06f, 0f), 0.05f, 0.12f, 8, 2);
                sb.Box(new Vector3(0.12f, -0.04f, 0f), new Vector3(0.1f, 0.03f, 0.03f), 3);
            }, 3);
            // Head: a microwave behind the safe door.
            d.Add(Anchor.Head, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.44f, 0.28f, 0.34f), 1);
                sb.Box(new Vector3(-0.05f, 0f, -0.172f), new Vector3(0.26f, 0.18f, 0.01f), 2, 2);
                Knobs(sb, new Vector3(0.15f, 0.07f, -0.18f), new Vector3(0f, -0.05f, 0f), 4, 0.015f);
            }, 3);
            // The face plate: a safe door with its combination dial and spoked handle. Body blows knock it off.
            d.Add(Anchor.Head, sb =>
            {
                sb.Box(new Vector3(0f, 0f, -0.25f), new Vector3(0.52f, 0.44f, 0.08f), 2);
                Disc(sb, new Vector3(-0.08f, 0.04f, -0.3f), 0.09f, 0.03f, 3, 12);
                Ring(sb, new Vector3(-0.08f, 0.04f, -0.32f), 0.11f, 2, 16);
                Vector3 hub = new Vector3(0.14f, -0.06f, -0.31f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i / 3f * Mathf.PI * 2f + 0.4f;
                    sb.Line(hub, hub + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.09f, 3);
                }
                sb.Box(new Vector3(-0.25f, 0.12f, -0.25f), new Vector3(0.04f, 0.08f, 0.1f), 3);
                sb.Box(new Vector3(-0.25f, -0.12f, -0.25f), new Vector3(0.04f, 0.08f, 0.1f), 3);
            }, 8, "plate");
            // Shoulders: truck tyres.
            d.Mirror(Anchor.Shoulder0, Anchor.Shoulder1, (sb, s) => Tyre(sb, new Vector3(s * 0.06f, 0.04f, 0f), 0.2f, 0.18f, AlongX, 1), 4);
            // Arms: exhaust pipe.
            d.Segment(Anchor.Upper0, 0.18f, 0.18f, 1, 5, 8); d.Segment(Anchor.Upper1, 0.18f, 0.18f, 1, 5, 8);
            d.Segment(Anchor.Fore0, 0.22f, 0.22f, 2, 6); d.Segment(Anchor.Fore1, 0.22f, 0.22f, 2, 6);
            // Fists: anvils, horn first.
            d.Mirror(Anchor.Fist0, Anchor.Fist1, (sb, s) =>
            {
                sb.Box(new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.14f, 0.32f), 2);
                sb.Box(new Vector3(0f, -0.08f, 0f), new Vector3(0.18f, 0.12f, 0.2f), 1);
                sb.Box(new Vector3(0f, -0.17f, 0f), new Vector3(0.3f, 0.06f, 0.28f), 2);
                sb.Prism(new Vector3(0f, 0.06f, 0.24f), 0.07f, 0.18f, 6, AlongZ, 3, 3, 0.15f);
            }, 7);
            return d;
        }

        // ---------------------------------------------------------------- 6. Ninefold: the stage

        static RobotDef Ninefold()
        {
            var d = new RobotDef
            {
                Name = "NINEFOLD", Tagline = "The main stage: amp stack, studio camera, spotlights", Tip = "It feints, it slips, and it punishes a blocked swing. Make it miss, then rush.",
                Hp = 140, Damage = 12, Windup = 0.46f, AttackMin = 1.1f, AttackMax = 2.0f, ComboMax = 3, ComboChance = 0.55f,
                GuardMin = 0.9f, GuardMax = 1.8f, HighBias = 0.5f, AdaptDelay = 0.6f, Feint = 0.18f, Slip = 0.12f, Counter = 0.45f,
                Smart = true, Weights = new float[] { 1, 0.9f, 0.7f, 0.9f }, Special = Special.Counter, Music = 4,
                Frame = new Frame { PelvisY = 1.0f, TorsoLift = 0.52f, Neck = 0.52f, ShoulderW = 0.58f, ShoulderY = 0.24f, ArmLen = 0.46f, Arms = true }
            };
            // Legs: road cases on mic-stand tripods.
            d.Add(Anchor.Base, sb =>
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 foot = new Vector3(s * 0.22f, 0f, 0f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i / 3f * Mathf.PI * 2f + 0.5f;
                        sb.Line(foot + Vector3.up * 0.28f, foot + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.2f, 2);
                    }
                    sb.Prism(foot + Vector3.up * 0.4f, 0.025f, 0.3f, 6, 2);
                    Vector3 c = foot + Vector3.up * 0.72f;
                    sb.Box(c, new Vector3(0.24f, 0.36f, 0.24f), 1);
                    for (int k = -1; k <= 1; k += 2)
                    for (int j = -1; j <= 1; j += 2)
                        sb.Box(c + new Vector3(k * 0.115f, j * 0.17f, -0.115f), new Vector3(0.04f, 0.04f, 0.04f), 3);
                }
            }, 0);
            // Pelvis: a flight case with latches.
            d.Add(Anchor.Pelvis, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.52f, 0.2f, 0.32f), 1);
                sb.Box(new Vector3(-0.15f, 0f, -0.165f), new Vector3(0.06f, 0.06f, 0.02f), 3);
                sb.Box(new Vector3(0.15f, 0f, -0.165f), new Vector3(0.06f, 0.06f, 0.02f), 3);
            }, 1);
            // Torso: a speaker cabinet with two cones and a knob strip on top.
            d.Add(Anchor.Torso, sb =>
            {
                sb.Box(Vector3.zero, new Vector3(0.7f, 0.72f, 0.4f), 1);
                sb.Box(new Vector3(0f, 0.31f, -0.2f), new Vector3(0.66f, 0.08f, 0.02f), 2);
                Knobs(sb, new Vector3(-0.24f, 0.31f, -0.215f), new Vector3(0.08f, 0f, 0f), 7, 0.018f);
                for (int i = 0; i < 2; i++)
                {
                    Vector3 c = new Vector3(0f, 0.1f - i * 0.3f, -0.2f);
                    Disc(sb, c, 0.13f, 0.02f, 2, 14);
                    Ring(sb, c + new Vector3(0f, 0f, -0.02f), 0.09f, 3, 12);
                    Disc(sb, c + new Vector3(0f, 0f, -0.02f), 0.035f, 0.02f, 3, 8);
                }
            }, 2);
            // Neck: a tripod pan head with its handle.
            d.Add(Anchor.Neck, sb =>
            {
                sb.Prism(Vector3.zero, 0.07f, 0.16f, 8, 1);
                sb.Box(new Vector3(0f, 0.07f, 0f), new Vector3(0.18f, 0.04f, 0.14f), 2);
                sb.Line(new Vector3(0.09f, 0.07f, 0f), new Vector3(0.3f, -0.02f, 0.05f), 3);
            }, 3);
            // Head: a studio camera - lens barrel forward, viewfinder hood, and a tally lamp crown.
            d.Add(Anchor.Head, sb =>
            {
                sb.Box(new Vector3(0f, 0f, 0.04f), new Vector3(0.28f, 0.26f, 0.36f), 1);
                sb.Prism(new Vector3(0f, -0.01f, -0.2f), 0.09f, 0.16f, 10, AlongZ, 2);
                Ring(sb, new Vector3(0f, -0.01f, -0.285f), 0.075f, 3, 10);
                Disc(sb, new Vector3(0f, -0.01f, -0.285f), 0.04f, 0.01f, 3, 8);
                sb.Box(new Vector3(0.16f, 0.1f, 0.06f), new Vector3(0.06f, 0.1f, 0.18f), 2);
                for (int i = -1; i <= 1; i++)
                    sb.Box(new Vector3(i * 0.08f, 0.17f - Mathf.Abs(i) * 0.02f, 0.02f), new Vector3(0.04f, 0.1f - Mathf.Abs(i) * 0.03f, 0.04f), 3, 3, 0.2f);
            }, 3);
            // Shoulders: spotlight cans aimed forward.
            d.Mirror(Anchor.Shoulder0, Anchor.Shoulder1, (sb, s) =>
            {
                sb.Prism(new Vector3(s * 0.06f, 0.05f, 0f), 0.11f, 0.26f, 10, AlongZ, 1, 2, 1.15f);
                Ring(sb, new Vector3(s * 0.06f, 0.05f, -0.135f), 0.12f, 3, 10);
                Disc(sb, new Vector3(s * 0.06f, 0.05f, -0.13f), 0.08f, 0.01f, 3, 10);
            }, 4);
            // Arms: patch cable.
            d.Segment(Anchor.Upper0, 0.1f, 0.1f, 1, 5, 6); d.Segment(Anchor.Upper1, 0.1f, 0.1f, 1, 5, 6);
            d.Segment(Anchor.Fore0, 0.13f, 0.13f, 2, 6, 6); d.Segment(Anchor.Fore1, 0.13f, 0.13f, 2, 6, 6);
            // Fists: amp heads, grille and knobs forward.
            d.Mirror(Anchor.Fist0, Anchor.Fist1, (sb, s) =>
            {
                sb.Box(Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), 2);
                sb.Box(new Vector3(0f, 0f, 0.14f), new Vector3(0.24f, 0.16f, 0.02f), 1, 3);
                for (int i = 0; i < 3; i++) sb.Line(new Vector3(-0.1f, -0.05f + i * 0.05f, 0.152f), new Vector3(0.1f, -0.05f + i * 0.05f, 0.152f), 3);
                sb.Box(new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.03f, 0.04f), 3);
            }, 7);
            return d;
        }
    }
}
