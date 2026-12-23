#nullable enable
// The few UnityEngine maths types the game's shape files use, so they compile outside Unity. Same names, same
// left-handed conventions (x right, y up, z forward) and same results as Unity's own; nothing here is Studio code.
namespace UnityEngine;

public struct Color32(byte r, byte g, byte b, byte a)
{
    public byte r = r, g = g, b = b, a = a;
}

public readonly record struct Vector3Int(int X, int Y, int Z);

public struct Vector2(float x, float y)
{
    public float x = x, y = y;

    public static Vector2 zero => default;

    public static Vector2 operator +(Vector2 a, Vector2 b) => new(a.x + b.x, a.y + b.y);
    public static Vector2 operator /(Vector2 a, float d) => new(a.x / d, a.y / d);

    public static Vector2 Lerp(Vector2 a, Vector2 b, float t)
    {
        t = Mathf.Clamp01(t);
        return new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
    }
}

public struct Vector3(float x, float y, float z)
{
    public float x = x, y = y, z = z;

    public static Vector3 zero => default;
    public static Vector3 one => new(1f, 1f, 1f);
    public static Vector3 up => new(0f, 1f, 0f);
    public static Vector3 right => new(1f, 0f, 0f);
    public static Vector3 forward => new(0f, 0f, 1f);

    public readonly float sqrMagnitude => Dot(this, this);
    public readonly float magnitude => MathF.Sqrt(sqrMagnitude);

    public readonly Vector3 normalized
    {
        get
        {
            float length = magnitude;
            return length > 1e-5f ? this / length : zero;
        }
    }

    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vector3 operator -(Vector3 a) => new(-a.x, -a.y, -a.z);
    public static Vector3 operator *(Vector3 a, float s) => new(a.x * s, a.y * s, a.z * s);
    public static Vector3 operator *(float s, Vector3 a) => a * s;
    public static Vector3 operator /(Vector3 a, float d) => new(a.x / d, a.y / d, a.z / d);

    public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

    public static Vector3 Cross(Vector3 a, Vector3 b) =>
        new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);

    public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
}

public struct Quaternion(float x, float y, float z, float w)
{
    public float x = x, y = y, z = z, w = w;

    public static Quaternion identity => new(0f, 0f, 0f, 1f);

    /// <summary>Turns by b, then by a.</summary>
    public static Quaternion operator *(Quaternion a, Quaternion b) => new(
        a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
        a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
        a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
        a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);

    public static Vector3 operator *(Quaternion q, Vector3 v)
    {
        var axis = new Vector3(q.x, q.y, q.z);
        Vector3 t = 2f * Vector3.Cross(axis, v);
        return v + q.w * t + Vector3.Cross(axis, t);
    }

    static Quaternion About(Vector3 axis, float degrees)
    {
        float half = degrees * MathF.PI / 360f, s = MathF.Sin(half);
        return new(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(half));
    }

    /// <summary>Unity's order: z first, then x, then y.</summary>
    public static Quaternion Euler(float x, float y, float z) =>
        About(Vector3.up, y) * About(Vector3.right, x) * About(Vector3.forward, z);

    /// <summary>The rotation that points +Z along forward, with +Y as near to upwards as it can be.</summary>
    public static Quaternion LookRotation(Vector3 forward, Vector3 upwards)
    {
        Vector3 f = forward.normalized, r = Vector3.Cross(upwards, f).normalized;
        if (r.sqrMagnitude < 0.5f) r = Vector3.right; // forward and upwards are parallel
        Vector3 u = Vector3.Cross(f, r);

        // The matrix with columns r, u, f as a quaternion, by its largest component.
        float trace = r.x + u.y + f.z;
        if (trace > 0f)
        {
            float s = MathF.Sqrt(trace + 1f) * 2f;
            return new((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s / 4f);
        }
        if (r.x > u.y && r.x > f.z)
        {
            float s = MathF.Sqrt(1f + r.x - u.y - f.z) * 2f;
            return new(s / 4f, (r.y + u.x) / s, (f.x + r.z) / s, (u.z - f.y) / s);
        }
        if (u.y > f.z)
        {
            float s = MathF.Sqrt(1f + u.y - r.x - f.z) * 2f;
            return new((r.y + u.x) / s, s / 4f, (u.z + f.y) / s, (f.x - r.z) / s);
        }
        else
        {
            float s = MathF.Sqrt(1f + f.z - r.x - u.y) * 2f;
            return new((f.x + r.z) / s, (u.z + f.y) / s, s / 4f, (r.y - u.x) / s);
        }
    }

    public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
    {
        t = Mathf.Clamp01(t);
        float dot = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, sign = dot < 0f ? -1f : 1f;
        float angle = MathF.Acos(MathF.Min(1f, MathF.Abs(dot))), ka = 1f - t, kb = t;
        if (angle > 1e-3f)
        {
            float sin = MathF.Sin(angle);
            ka = MathF.Sin(ka * angle) / sin;
            kb = MathF.Sin(kb * angle) / sin;
        }
        kb *= sign;
        var q = new Quaternion(a.x * ka + b.x * kb, a.y * ka + b.y * kb, a.z * ka + b.z * kb, a.w * ka + b.w * kb);
        float k = 1f / MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
        return new(q.x * k, q.y * k, q.z * k, q.w * k);
    }
}

public struct Bounds
{
    public Vector3 min, max;

    public Bounds(Vector3 center, Vector3 size)
    {
        min = center - size * 0.5f;
        max = center + size * 0.5f;
    }

    public void Encapsulate(Vector3 p)
    {
        min = new(MathF.Min(min.x, p.x), MathF.Min(min.y, p.y), MathF.Min(min.z, p.z));
        max = new(MathF.Max(max.x, p.x), MathF.Max(max.y, p.y), MathF.Max(max.z, p.z));
    }
}

public static class Mathf
{
    public const float PI = MathF.PI;

    public static float Sin(float a) => MathF.Sin(a);
    public static float Cos(float a) => MathF.Cos(a);
    public static float Abs(float a) => MathF.Abs(a);
    public static float Sqrt(float a) => MathF.Sqrt(a);
    public static float Pow(float a, float p) => MathF.Pow(a, p);
    public static float Min(float a, float b) => MathF.Min(a, b);
    public static float Max(float a, float b) => MathF.Max(a, b);
    public static float Clamp01(float a) => Math.Clamp(a, 0f, 1f);
    /// <summary>Unity's: 1 for zero.</summary>
    public static float Sign(float a) => a >= 0f ? 1f : -1f;
    public static int RoundToInt(float a) => (int)MathF.Round(a);
}
