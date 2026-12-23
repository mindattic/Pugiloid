using System;

namespace ScrapFighter
{
    /// <summary>The few Unity maths functions the rules need, with Unity's own results (RSB-T42): nothing here may use UnityEngine.</summary>
    static class Num
    {
        public static float Abs(float v) => Math.Abs(v);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float v, float least, float most) => v < least ? least : v > most ? most : v;
        public static int Clamp(int v, int least, int most) => v < least ? least : v > most ? most : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float MoveTowards(float from, float to, float step) =>
            Math.Abs(to - from) <= step ? to : from + (to - from >= 0f ? step : -step);
        public static float Exp(float v) => (float)Math.Exp(v);
        public static float Sin(float v) => (float)Math.Sin(v);
        public static float Sqrt(float v) => (float)Math.Sqrt(v);
        public static float Pow(float v, float p) => (float)Math.Pow(v, p);
        public const float PI = (float)Math.PI;
    }
}
