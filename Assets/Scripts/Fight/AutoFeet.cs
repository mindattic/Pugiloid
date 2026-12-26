using UnityEngine;

namespace ScrapJockey
{
    /// <summary>
    /// The pilot's footwork (RSB-T124). The machine sees to it, as the other one's does: it comes in to where every punch reaches, gives
    /// ground when it's crowded, and circles one way and then the other. The hands are the pilot's. A dodge back is the pilot's too, and
    /// the feet let it stand for a moment before they come in again.
    /// </summary>
    public sealed class AutoFeet
    {
        const float Near = 2.35f, Far = 2.75f, Circling = 0.4f;
        float hold, turnIn, across;
        bool closing;

        public void Fill(ref PilotInput p, float range, float dt)
        {
            if (p.Move.sqrMagnitude > 0.01f)
            {
                if (p.Move.y < -0.2f) hold = 0.5f;
                return;
            }
            if (hold > 0f) { hold -= dt; return; }
            turnIn -= dt;
            if (turnIn <= 0f)
            {
                turnIn = Random.Range(0.9f, 2.4f);
                across = Random.value < 0.25f ? 0f : Random.value < 0.5f ? -Circling : Circling;
            }
            // Once it sets off it comes all the way in, so it doesn't stutter on the edge.
            closing = range > (closing ? Far - 0.2f : Far);
            p.Move = new Vector2(across, closing ? 0.8f : range < Near ? -0.5f : 0f);
            p.AutoMove = true;
        }
    }
}
