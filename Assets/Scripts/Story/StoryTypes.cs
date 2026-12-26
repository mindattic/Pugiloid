namespace ScrapJockey
{
    /// <summary>Everyone who can speak in the story (RSB-T49).</summary>
    public enum Who
    {
        None, Clerk, Bettany, Ossian, Wren, WrenGrown, Dov, Thole, Dray, Vantongeren, Mostyn, Lisk, Jory, Bram, Vey, Sunniva, Abara, Sharie
    }

    /// <summary>The places a scene can be set in. Corner is the Well again, seen from the stool between rounds.</summary>
    public enum Place { Well, Corner, Shop, Gallery, Window, Hatch }

    public enum BeatKind
    {
        Say,      // a line
        Caption,  // where and when, over the first look at a place
        Do,       // something Nine does: one press
        Enter, Leave,
        Wide,     // back to the whole room
        Light,    // bring the lights to a level
        Sting,    // a short sound
        Open,     // the hatch opens
        Burn,     // the file catches
        Choose    // the one real choice
    }

    public enum Sting { Bell, Settle, Low, Rise, Signal, Door }

    /// <summary>One thing that happens in a scene.</summary>
    public sealed class Beat
    {
        public BeatKind Kind;
        public Who Who;
        public string Text = "";
        /// <summary>Said straight to Nine, which is to say to the camera.</summary>
        public bool ToNine;
        public float Level = 1f;
        public Sting Sting;
        /// <summary>Only happens after this was done with the file: StoryScript.Opened or Kept.</summary>
        public string Only;
    }

    public sealed class Scene
    {
        public string Id;
        public Place Place;
        /// <summary>Who is there from the start, left to right. Anyone who comes in later has a place kept.</summary>
        public Who[] Cast;
        public Beat[] Beats;
        /// <summary>A fighter standing in the ring behind them.</summary>
        public string Fighter;
        /// <summary>After hours: nobody in the stands, and nobody at your corner who isn't in the scene.</summary>
        public bool Empty;
        public bool Has(Who w) => System.Array.IndexOf(Cast, w) >= 0;
    }

    /// <summary>One line from the corner between rounds.</summary>
    public sealed class CornerLine
    {
        public Who Who;
        public string Text;
        public CornerLine(Who who, string text) { Who = who; Text = text; }
    }

    /// <summary>One matter before the Clerk, and everything said round it. It's fought one against one: Nine for the client, and one jockey for the other side.</summary>
    public sealed class Settlement
    {
        public string Fighter;          // whose robot, by its name on the roster
        public Who Jockey;              // who drives it, alone
        public string JockeyName, For;  // as the docket lists them: the jockey, and whose side that is
        public string Client;           // who has hired Nine
        public float House = 0.5f;      // how full the Well is for it: a quarrel over soup is a few dozen people, a ship's future is everybody (RSB-T92)
        public string Matter;           // what it's for, as it reads after "fight for:"
        public string Settled;          // what a win settles
        public Scene[] Before, After;
        public Scene Lost, Appeal;
        /// <summary>After round one, then after round two.</summary>
        public CornerLine[] Corner;
        /// <summary>Who stands with Nine once this is settled, and what they do there.</summary>
        public Who[] Joins;
        public string Role;
    }
}
