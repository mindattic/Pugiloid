#nullable enable
using System.Buffers.Binary;
using ScrapFighter.Studio.Contract;
using UnityEngine;

namespace ScrapFighter.Studio.UiHost;

/// <summary>
/// The one place Unity's left-handed space becomes three.js's right-handed one: Z is flipped. A point or a normal is
/// (x, y, -z), a rotation (-x, -y, z, w), and a triangle's corners run the other way round.
/// </summary>
public static class Wire
{
    static Vector3 Flip(Vector3 v) => new(v.x, v.y, -v.z);

    public static PartMesh Mesh(PartSpec part)
    {
        MetalBuilder m = part.Shape;
        int triangles = m.Tris.Count / 3;
        var positions = new Floats(triangles * 3);
        var outline = new Floats(triangles * 3);
        var normals = new Floats(triangles);
        var materials = new byte[triangles * 3];
        for (int t = 0; t < triangles; t++)
        {
            int a = m.Tris[t * 3], b = m.Tris[t * 3 + 1], c = m.Tris[t * 3 + 2];
            foreach (int i in (ReadOnlySpan<int>)[a, c, b])
            {
                positions.Add(Flip(m.Verts[i]));
                outline.Add(Flip(m.Smooth[i]));
            }
            normals.Add(Flip(m.Normals[a]));
            Color32 k = m.Colors[a];
            (materials[t * 3], materials[t * 3 + 1], materials[t * 3 + 2]) = (k.r, k.g, k.b);
        }
        return new(Workshop.SlotOf(part), triangles, positions.Base64(), outline.Base64(), normals.Base64(), Convert.ToBase64String(materials));
    }

    /// <summary>Where every part of a robot is, on guard and with its hands down.</summary>
    public static PlacedPart[] Parts(Robot robot)
    {
        RobotDef def = Workshop.Make(robot.Plan());
        Pose guard = Rigging.Stand(def, true), down = Rigging.Stand(def, false);
        return [.. def.Parts.Select(p =>
        {
            string slot = Workshop.SlotOf(p);
            return new PlacedPart(slot, robot.From[slot], p.Order, Placed(guard, p), Placed(down, p));
        })];
    }

    static double[] Placed(Pose pose, PartSpec part)
    {
        int a = (int)part.Anchor;
        Vector3 p = Flip(pose.Pos[a]), s = pose.ScaleOf(part);
        Quaternion q = pose.Rot[a];
        return [.. new[] { p.x, p.y, p.z, -q.x, -q.y, q.z, q.w, s.x, s.y, s.z }.Select(f => Math.Round(f, 5))];
    }

    sealed class Floats(int points)
    {
        readonly byte[] bytes = new byte[points * 12];
        int at;

        public void Add(Vector3 v)
        {
            foreach (float f in (ReadOnlySpan<float>)[v.x, v.y, v.z])
            {
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(at), f);
                at += 4;
            }
        }

        public string Base64() => Convert.ToBase64String(bytes);
    }
}
