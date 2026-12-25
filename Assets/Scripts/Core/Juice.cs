using UnityEngine;
using UnityEngine.InputSystem;

namespace ScrapFighter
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
        int resumedFrame = -1;
        float rumbleLeft;
        Gamepad rumbling;

        void Awake() => I = this;

        /// <summary>A hit-stop runs on real time, so trials, which don't, go without.</summary>
        public void HitStop(float seconds) => stopLeft = Trials.On ? 0f : Mathf.Max(stopLeft, seconds);
        public void Shake(float amount) => shake = Mathf.Max(shake, amount);
        public void Flash(float alpha) => flash = Mathf.Max(flash, alpha);

        /// <summary>The game's pause overrides hit-stop; both drive Time.timeScale from here only.</summary>
        public void SetPaused(bool p)
        {
            if (paused && !p) resumedFrame = Time.frameCount;
            paused = p;
            if (p) StopRumble();
        }

        /// <summary>Shakes the pad for a moment (RSB-T18); never while the bot is boxing.</summary>
        public void Rumble(float low, float high, float seconds)
        {
            Gamepad pad = Gamepad.current;
            if (pad == null || PlayerRig.I == null || PlayerRig.I.Autoplay) return;
            if (rumbling != null && rumbling != pad) StopRumble();
            rumbling = pad;
            rumbleLeft = Mathf.Max(rumbleLeft, seconds);
            pad.SetMotorSpeeds(low, high);
        }

        void StopRumble()
        {
            rumbleLeft = 0f;
            if (rumbling != null && rumbling.added) rumbling.SetMotorSpeeds(0f, 0f);
            rumbling = null;
        }

        void OnDisable() => StopRumble();

        /// <summary>
        /// True only for the game's pause, not for a hit-stop (which also zeroes Time.timeScale). Still true on the frame
        /// it ends, so the button that picked RESUME isn't also a punch.
        /// </summary>
        public bool Paused => paused || Time.frameCount == resumedFrame;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (stopLeft > 0f) stopLeft -= dt;
            if (rumbleLeft > 0f) { rumbleLeft -= dt; if (rumbleLeft <= 0f) StopRumble(); }
            Time.timeScale = paused || stopLeft > 0f ? 0f : 1f;

            shake = Mathf.MoveTowards(shake, 0f, dt * 0.9f);
            ShakeOffset = shake > 0.0005f ? Random.insideUnitSphere * shake : Vector3.zero;
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.2f);
            FlashAlpha = flash;
        }
    }
}
