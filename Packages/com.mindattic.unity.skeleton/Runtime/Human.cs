using UnityEngine;

namespace MindAttic.Skeletons
{
    /// <summary>
    /// The human body. Segment masses and centres are de Leva's for men (1996, "Adjustments to Zatsiorsky-Seluyanov's segment inertia
    /// parameters"). Lengths are the usual shares of height after Drillis and Contini. Ranges of movement are the ordinary clinical
    /// ones, where sources differ by ten or twenty degrees. Strengths are round figures for a fit adult, to be tuned.
    /// At rest it stands with its arms hanging and its palms to its thighs, facing +Z. L is its own left, at -X.
    /// </summary>
    public static class Human
    {
        public const string Pelvis = "Pelvis", Abdomen = "Abdomen", Chest = "Chest", Neck = "Neck", Head = "Head";
        public const string ClavicleL = "ClavicleL", UpperArmL = "UpperArmL", ForearmL = "ForearmL", HandL = "HandL";
        public const string ClavicleR = "ClavicleR", UpperArmR = "UpperArmR", ForearmR = "ForearmR", HandR = "HandR";
        public const string ThighL = "ThighL", ShankL = "ShankL", FootL = "FootL", ThighR = "ThighR", ShankR = "ShankR", FootR = "FootR";

        // Shares of standing height.
        public const float UpperArm = 0.186f, Forearm = 0.146f, Hand = 0.108f, Thigh = 0.245f, Shank = 0.246f, AnkleHigh = 0.039f, FootLong = 0.152f;
        public const float HalfShoulders = 0.129f, HalfHips = 0.0955f, HipHigh = Thigh + Shank + AnkleHigh, ShoulderHigh = 0.818f, NeckHigh = 0.87f;

        /// <summary>Someone this tall, in metres, and this heavy, in kilograms.</summary>
        public static SkeletonDef Build(float height = 1.75f, float mass = 73f)
        {
            float h = height;
            Vector3 V(float x, float y, float z) => new Vector3(x * h, y * h, z * h);
            var d = new SkeletonDef("Human");
            void Set(Bone b, float centre, float radius, float strength)
            {
                b.Centre = centre;
                b.Radius = radius * h;
                b.Strength = strength;
            }

            // The trunk in three, each sharing the rise from the hips to the base of the neck.
            float trunk = NeckHigh - HipHigh;
            Set(d.Add(Pelvis, null, V(0f, HipHigh, 0f), V(0f, trunk * 0.25f, 0f), BoneLimits.Free, mass * 0.1117f), 0.4f, 0.075f, 300f);
            Set(d.Add(Abdomen, Pelvis, V(0f, trunk * 0.25f, 0f), V(0f, trunk * 0.3f, 0f), new BoneLimits(-15f, 45f, -15f, 15f, -20f, 20f), mass * 0.1633f), 0.5f, 0.07f, 300f);
            Set(d.Add(Chest, Abdomen, V(0f, trunk * 0.3f, 0f), V(0f, trunk * 0.45f, 0f), new BoneLimits(-15f, 35f, -35f, 35f, -20f, 20f), mass * 0.1596f), 0.55f, 0.085f, 300f);
            Set(d.Add(Neck, Chest, V(0f, trunk * 0.45f, 0f), V(0f, 0.03f, 0f), new BoneLimits(-30f, 25f, -40f, 40f, -20f, 20f), 0f), 0.5f, 0.03f, 40f);
            Set(d.Add(Head, Neck, V(0f, 0.03f, 0f), V(0f, 0.1f, 0f), new BoneLimits(-30f, 25f, -40f, 40f, -25f, 25f), mass * 0.0694f), 0.5f, 0.05f, 40f);

            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0f ? "L" : "R";
                BoneLimits J(BoneLimits right) => side < 0f ? right.Mirrored : right;
                // The shoulder blade and collarbone carry the arm's root forward, back and up.
                float high = ShoulderHigh - HipHigh - trunk * 0.55f;
                Set(d.Add("Clavicle" + s, Chest, V(side * 0.02f, high, 0f), V(side * (HalfShoulders - 0.02f), 0f, 0f), J(new BoneLimits(-10f, 10f, -30f, 25f, -10f, 40f)), 0f), 0.5f, 0.02f, 80f);
                // Forward is minus X. Out from the side is plus Z on the right, and across the body is minus.
                Set(d.Add("UpperArm" + s, "Clavicle" + s, V(side * (HalfShoulders - 0.02f), 0f, 0f), V(0f, -UpperArm, 0f), J(new BoneLimits(-180f, 60f, -90f, 90f, -50f, 170f)), mass * 0.0271f), 0.5772f, 0.027f, 90f);
                // The elbow only bends; the turn of the palm is the forearm's twist.
                Set(d.Add("Forearm" + s, "UpperArm" + s, V(0f, -UpperArm, 0f), V(0f, -Forearm, 0f), J(new BoneLimits(-150f, 0f, -80f, 80f, 0f, 0f)), mass * 0.0162f), 0.4574f, 0.022f, 70f);
                Set(d.Add("Hand" + s, "Forearm" + s, V(0f, -Forearm, 0f), V(0f, -Hand, 0f), J(new BoneLimits(-30f, 20f, 0f, 0f, -70f, 80f)), mass * 0.0061f), 0.4f, 0.024f, 15f);

                Set(d.Add("Thigh" + s, Pelvis, V(side * HalfHips, 0f, 0f), V(0f, -Thigh, 0f), J(new BoneLimits(-120f, 20f, -45f, 45f, -25f, 45f)), mass * 0.1416f), 0.4095f, 0.045f, 250f);
                Set(d.Add("Shank" + s, "Thigh" + s, V(0f, -Thigh, 0f), V(0f, -Shank, 0f), J(new BoneLimits(0f, 140f, -5f, 5f, 0f, 0f)), mass * 0.0433f), 0.4395f, 0.032f, 220f);
                Set(d.Add("Foot" + s, "Shank" + s, V(0f, -Shank, 0f), V(0f, -AnkleHigh, FootLong * 0.7f), J(new BoneLimits(-20f, 45f, -10f, 10f, -20f, 30f)), mass * 0.0137f), 0.4415f, 0.022f, 130f);
            }
            return d;
        }
    }
}
