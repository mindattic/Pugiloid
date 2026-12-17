using UnityEngine;

namespace ServoBout
{
    /// <summary>
    /// Hit-stop and screen shake (RSB-T2). Hit-stop freezes game time for a few frames on a solid impact; shake is a
    /// decaying random offset the camera rig adds on top of its own pose. Everything here runs on unscaled time.
    /// </summary>
    public sealed class Juice : MonoBehaviour
    {
        public static Juice I { get; private set; }

        public Vector3 ShakeOffset { get; private set; }
        public float FlashAlpha { get; private set; }     // full-screen red flash the HUD draws when you're hit

        float stopLeft, shake, flash;
        bool paused;

        void Awake() => I = this;

        public void HitStop(float seconds) => stopLeft = Mathf.Max(stopLeft, seconds);
        public void Shake(float amount) => shake = Mathf.Max(shake, amount);
        public void Flash(float alpha) => flash = Mathf.Max(flash, alpha);

        /// <summary>The game's pause overrides hit-stop; both drive Time.timeScale from here only.</summary>
        public void SetPaused(bool p) => paused = p;

        /// <summary>True only for the game's pause, not for a hit-stop (which also zeroes Time.timeScale).</summary>
        public bool Paused => paused;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (stopLeft > 0f) stopLeft -= dt;
            Time.timeScale = paused || stopLeft > 0f ? 0f : 1f;

            shake = Mathf.MoveTowards(shake, 0f, dt * 0.9f);
            ShakeOffset = shake > 0.0005f ? Random.insideUnitSphere * shake : Vector3.zero;
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.2f);
            FlashAlpha = flash;
        }
    }
}
