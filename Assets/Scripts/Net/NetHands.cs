namespace ScrapJockey
{
    /// <summary>The pilot's controls as the online rules take them (RSB-T43), so a VS bout is played on the same buttons.</summary>
    public static class NetHands
    {
        // In fifths, so a trembling trigger isn't sixty messages a second.
        static float Ease(PilotInput p, int s) => p.GuardHigh(s) || p.GuardLow(s) ? UnityEngine.Mathf.Round((1f - p.Depth(s)) * 5f) / 5f : 0f;

        /// <summary>Sends this frame's controls. Two punches pressed in one frame go as two messages.</summary>
        public static void Send(NetClient net, PilotInput p)
        {
            Held h = Held.None;
            if (p.GuardHigh0) h |= Held.High0;
            if (p.GuardLow0) h |= Held.Low0;
            if (p.GuardHigh1) h |= Held.High1;
            if (p.GuardLow1) h |= Held.Low1;
            if (p.LeanLeftHeld || p.LeanLeft) h |= Held.LeanLeft;
            if (p.LeanRightHeld || p.LeanRight) h |= Held.LeanRight;
            if (p.Duck || p.Height < -0.45f) h |= Held.Duck;
            if (p.Height > 0.45f) h |= Held.Tall;
            if (p.Weight < -0.45f) h |= Held.LeadFoot;
            if (p.Weight > 0.45f) h |= Held.RearFoot;
            var now = new FighterInput { Held = h, X = p.Move.x, Y = p.Move.y, Punch = FighterInput.NoPunch, Ease0 = Ease(p, 0), Ease1 = Ease(p, 1) };
            bool any = false;
            for (int s = 0; s < 2; s++)
                for (int t = 0; t < 3; t++)
                {
                    if (!(t == 0 ? p.Straight(s) : t == 1 ? p.Hook(s) : p.Upper(s))) continue;
                    now.Punch = Combos.Code(s, (PunchType)t);
                    net.Send(now);
                    any = true;
                }
            if (!any) net.Send(now);
        }
    }
}
