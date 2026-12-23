namespace ScrapFighter
{
    /// <summary>The buttons that reach an opening. The openings themselves are in Rules, which knows nothing of keys (RSB-T42).</summary>
    public static class OpeningKeys
    {
        public static string Of(Spot s)
        {
            GameInput gi = GameInput.I;
            if (gi == null) return "";
            PunchType t = s == Spot.Face ? PunchType.Straight : s == Spot.HeadLeft || s == Spot.HeadRight ? PunchType.Hook : PunchType.Upper;
            if (s == Spot.Face || s == Spot.Chin) return gi.PunchLabel(0, t) + " / " + gi.PunchLabel(1, t);
            return gi.PunchLabel(s == Spot.HeadLeft || s == Spot.BodyLeft ? 0 : 1, t);
        }
    }
}
