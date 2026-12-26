namespace ScrapJockey
{
    /// <summary>
    /// Everything said in the story (RSB-T49), and how each matter is settled. Names, facts and events come from
    /// docs/story-bible.md. Nine never speaks: what Nine does is a Do or a Choose. A speech is never more than three lines
    /// on the screen, about 170 letters. If("opened") and If("kept") lines are only said after that choice.
    /// The ten duels are in StorySeason.cs; the opening, the choice and the endings are here.
    /// </summary>
    public static partial class StoryScript
    {
        public const string Opened = "opened", Kept = "kept";

        // ---------------------------------------------------------------- the shorthand it's written in

        /// <summary>Said to whoever spoke last.</summary>
        static Beat Say(Who who, string text) => new Beat { Kind = BeatKind.Say, Who = who, Text = text };
        /// <summary>Said to Nine.</summary>
        static Beat Nine(Who who, string text) => new Beat { Kind = BeatKind.Say, Who = who, Text = text, ToNine = true };
        static Beat Where(string text) => new Beat { Kind = BeatKind.Caption, Text = text };
        static Beat Do(string text, Who with = Who.None) => new Beat { Kind = BeatKind.Do, Text = text, Who = with };
        static Beat Enter(Who who) => new Beat { Kind = BeatKind.Enter, Who = who };
        static Beat Leave(Who who) => new Beat { Kind = BeatKind.Leave, Who = who };
        static Beat Wide => new Beat { Kind = BeatKind.Wide };
        static Beat Lights(float level) => new Beat { Kind = BeatKind.Light, Level = level };
        static Beat Sound(Sting s) => new Beat { Kind = BeatKind.Sting, Sting = s };
        static Beat If(string choice, Beat b) { b.Only = choice; return b; }

        static Scene At(string id, Place place, Who[] cast, params Beat[] beats) => new Scene { Id = id, Place = place, Cast = cast, Beats = beats };
        static Scene Ring(string id, string fighter, Who[] cast, params Beat[] beats) => new Scene { Id = id, Place = Place.Well, Cast = cast, Beats = beats, Fighter = fighter };
        static Scene Shut(Scene s) { s.Empty = true; return s; }
        static Who[] People(params Who[] who) => who;

        // ---------------------------------------------------------------- the opening

        public static readonly Scene[] Opening =
        {
            At("opening", Place.Window, People(Who.Wren, Who.Bettany),
                Where("THE LONG PATIENCE. TWELVE SHIPS. YEAR 120 OF 240."),
                Nine(Who.Wren, "That one's Tau Ceti. Straight up from the bolt, then right a bit. The one out of the back window's the Sun."),
                Nine(Who.Wren, "They're the same size now. We're nearly halfway. Nobody who got on is still here, and nobody who's here gets off."),
                Enter(Who.Bettany),
                Say(Who.Bettany, "Is that water going somewhere, or have you just brought it out to see the sights?"),
                Say(Who.Wren, "It's going to the workshop. I'm showing Nine the star."),
                Say(Who.Bettany, "Nine has seen the star."),
                Say(Who.Wren, "Everyone's seen it. Nobody looks."),
                Nine(Who.Bettany, "The Council's reading something out. There's work in it, by the sound. Come and hear it standing next to people.")),

            At("terms", Place.Gallery, People(Who.Wren, Who.Bettany, Who.Clerk, Who.Abara),
                Where("THE COUNCIL GALLERY"),
                Say(Who.Abara, "The engines have been lit for a hundred and twenty years. In seventy days we put them out, turn every ship round, and light them again to slow down."),
                Say(Who.Abara, "Twelve ships have to turn as one. If two of them aren't speaking, they'll hit each other."),
                Say(Who.Wren, "Are two of them not speaking?"),
                Say(Who.Clerk, "There are ten matters on my docket. One of them concerns soup."),
                Say(Who.Bettany, "The War started over a water tap, Ines."),
                Say(Who.Clerk, "I have not forgotten. Nineteen months. Two thousand one hundred and twelve people. That is why it is all written down now, and why it is all fought in the Well."),
                Say(Who.Abara, "So the docket's to be clear by the day we turn. One jockey a side, one machine a side, and everybody abides by it."),
                Nine(Who.Abara, "Most ships keep a jockey of their own. Arc Nine keeps one for hire. I expect you're about to be busy.")),

            At("workshop", Place.Shop, People(Who.Bettany, Who.Ossian, Who.Wren, Who.Clerk),
                Where("ARC NINE. THE WORKSHOP."),
                Say(Who.Ossian, "There you go. Left wrist, off a bread mixer in Arc Two. You did nineteen years of bread, didn't you? Yes, you did."),
                Say(Who.Wren, "He does this."),
                Nine(Who.Ossian, "There's nothing on ARC-9 the Flotilla still wants. That's the rule. I've a list of where it all came from, if you like lists."),
                Say(Who.Wren, "You'll be shown the list."),
                Nine(Who.Bettany, "A Scrap Jockey builds it, mends it, drives it, and gets hit in it. Somebody else has the quarrel. You have the bruises, and the fee."),
                Say(Who.Wren, "Half before, half after."),
                Say(Who.Ossian, "Dents cost scrap to knock out. Whatever's left over, we can tune it with. It would like to be quicker. It's told me."),
                Say(Who.Bettany, "You don't have to like who's paying. You don't have to think they're right. You have to turn up, so they don't."),
                Say(Who.Wren, "We did it at school. Gen Nought got on. Gen One heard all about it. We're Gen Three. Nobody asked us."),
                Say(Who.Bettany, "And nobody gets off, and nobody can sleep through it. So we have it out, one a side, with a bell."),
                Nine(Who.Bettany, "I drove the first Scrapper there ever was. It taught me two things. Stand right, and the rest is arithmetic."),
                Say(Who.Wren, "That's one thing."),
                Say(Who.Bettany, "Ask me for the other when you've got the first."),
                Enter(Who.Clerk),
                Nine(Who.Clerk, "Forgive me, the door was open. The salvage crews would like to hire you. It is about where one may sit."),
                Wide,
                Do("PUT YOUR HAND ON THE CRADLE"),
                Nine(Who.Ossian, "There. Now you've met."))
        };

        // ---------------------------------------------------------------- after bout nine

        static Scene Truth => Shut(Ring("9-truth", "VESPER", People(Who.Ossian, Who.Wren, Who.Bettany, Who.Clerk, Who.Sunniva),
            Lights(0.8f),
            Where("THE WELL. THE STANDS ARE EMPTY."),
            Say(Who.Sunniva, "Do you want to tell it, or shall I?"),
            Say(Who.Bettany, "I was hired by Arc Nine. I was winning."),
            Say(Who.Bettany, "Nine had the pump. If I won, Nine kept it, and the War went on. They'd have come for it that night, all of them, with pipe."),
            Say(Who.Bettany, "So I put my hands down."),
            Say(Who.Wren, "On purpose?"),
            Say(Who.Bettany, "I stood wrong, on purpose, for a whole round. It's harder than it sounds."),
            Say(Who.Ossian, "Who knew?"),
            Say(Who.Bettany, "The other jockey. You can feel it through the cradle when somebody lets you. Never said a word, and dead now."),
            Say(Who.Sunniva, "I thought it was me. All that time you didn't come home. I thought I'd done something."),
            Say(Who.Bettany, "You'd have asked me how I lost. You always asked. I couldn't have lied to you, so I stayed at work."),
            Say(Who.Clerk, "I have read one thousand nine hundred and fifteen matters aloud, on the strength of that first one. I should like to sit down."),
            Nine(Who.Sunniva, "It's yours, Nine. Break the seal and all twelve ships have it by morning. Leave it, and it's the six of us."),
            Nine(Who.Bettany, "Don't look at me. I've had my turn."),
            new Beat { Kind = BeatKind.Choose, Who = Who.Sunniva, Text = "BREAK THE SEAL|LEAVE IT SHUT" }));

        public static readonly Scene FileOpened = Ring("9-opened", null, People(Who.Thole, Who.Vey, Who.Bettany, Who.Clerk, Who.Lisk, Who.Dray),
            Where("THE WELL. EVERY SEAT TAKEN."),
            Nine(Who.Clerk, "This is the file of the first duel. I will read all of it, and then I will answer for it."),
            Say(Who.Clerk, "\"In the third round the jockey for Arc Nine lowered her guard, and did not raise it again. She had been ahead.\""),
            Wide,
            Say(Who.Dray, "So it was fixed."),
            Say(Who.Thole, "It was given. There's a difference. I've had to learn it lately."),
            Say(Who.Vey, "I was sixteen that year. Because of that, I got to be seventeen."),
            Say(Who.Lisk, "There are nine drawers of cards. In that last week I had started a tenth. It is still empty. I never knew whom to thank."),
            Say(Who.Clerk, "People are leaving."),
            Say(Who.Bettany, "They're entitled."),
            Say(Who.Clerk, "More of them are not."),
            Nine(Who.Bettany, "Forty-one years I've been working out what to say if that ever got read. It turns out nobody wants a speech."),
            Do("STAND NEXT TO HER", Who.Bettany));

        public static readonly Scene FileKept = Ring("9-kept", null, People(Who.Sunniva, Who.Clerk, Who.Ossian, Who.Wren, Who.Bettany),
            Lights(0.9f),
            Nine(Who.Sunniva, "Then you'd better have it. I've carried it long enough to know what it weighs."),
            Do("TAKE THE FILE", Who.Sunniva),
            Say(Who.Clerk, "I read what is put in front of me. Nothing has been put in front of me."),
            Say(Who.Ossian, "I'll find a place for it. I'll put it under hips."),
            Where("THE NEXT EVENING"),
            Say(Who.Wren, "She's coming in the front. Nine, look. She's using the front door."),
            Sound(Sting.Door),
            Enter(Who.Bettany),
            Say(Who.Clerk, "Good evening, Bettany."),
            Say(Who.Bettany, "Ines. You've let those hinges go."),
            Say(Who.Sunniva, "I could walk you home, after. If it's on your way."),
            Say(Who.Bettany, "It's never been on my way. Yes. All right."));

        // ---------------------------------------------------------------- the end

        public static readonly Scene EndOpened = Ring("end-opened", null, People(Who.Sunniva, Who.Bettany, Who.Wren, Who.Clerk, Who.Abara),
            Where("TURNOVER DAY. THE WELL. EVERY SEAT TAKEN."),
            Say(Who.Abara, "All ships. The last war door went out of the lock at noon. Put them out."),
            Sound(Sting.Low),
            Lights(0.75f),
            Wide,
            Say(Who.Wren, "What's that?"),
            Say(Who.Bettany, "That's nothing. That's what it sounds like. A hundred and twenty years, and nobody's ever heard it."),
            Say(Who.Clerk, "Arc One is turning. Arc Two. Arc Three."),
            Say(Who.Sunniva, "They could all have hit each other."),
            Say(Who.Bettany, "They could have done that any day for forty-one years."),
            Say(Who.Clerk, "Arc Eleven. Arc Twelve."),
            Say(Who.Clerk, "Arc Nine."),
            Nine(Who.Abara, "Twelve. I've been wanting to say that number out loud all week."),
            Lights(1f),
            Sound(Sting.Rise),
            Say(Who.Wren, "It's come back. It feels just the same."),
            Say(Who.Bettany, "It would. We're only going the other way about it."),
            Say(Who.Clerk, "It is settled."),
            Sound(Sting.Settle));

        public static readonly Scene EndKept = Shut(Ring("end-kept", null, People(Who.Bettany, Who.Sunniva, Who.Wren, Who.Clerk),
            Lights(0.85f),
            Where("TURNOVER DAY. THE WELL, AFTER HOURS."),
            Say(Who.Clerk, "The last war door went out of the lock at noon. All twelve ships have turned. I counted them aloud. I thought somebody ought to."),
            Say(Who.Wren, "It went so quiet. Did you hear it?"),
            Say(Who.Bettany, "I heard it. I've been waiting for it since I was thirty."),
            Nine(Who.Bettany, "Have you still got that file?"),
            Do("GIVE HER THE FILE", Who.Bettany),
            Say(Who.Sunniva, "Mum."),
            Say(Who.Bettany, "It kept the peace till there was something better to keep it with. It can stop now."),
            new Beat { Kind = BeatKind.Burn },
            Say(Who.Wren, "Won't people want to know?"),
            Say(Who.Bettany, "They'd want somebody to thank. I'd have to stand still for it."),
            Say(Who.Sunniva, "I'd have liked them to know."),
            Say(Who.Bettany, "You know."),
            Say(Who.Clerk, "It is settled."),
            Sound(Sting.Settle)));

        /// <summary>Another Wren, five generations on, and another Nine: whoever drives ARC-9 by then.</summary>
        public static readonly Scene Last = At("last", Place.Hatch, People(Who.WrenGrown),
            Where("A HUNDRED AND TWENTY YEARS ON. LANDER ONE."),
            Nine(Who.WrenGrown, "First in the queue. This place has been in my family since the Turnover. There was a Wren who used to come down and check it was still here."),
            Nine(Who.WrenGrown, "She carried the water for a jockey. I've still got the bucket. You've still got the robot. I think that's nearly everything."),
            Say(Who.Vantongeren, "This is your pilot. There's always been a Vantongeren. That was the best landing anyone has ever made on this planet."),
            Say(Who.WrenGrown, "It's the only one anyone's made with people in."),
            Say(Who.Vantongeren, "So nobody can argue. Mind the light when the door goes up. It's a bigger lamp than you're used to."),
            new Beat { Kind = BeatKind.Open },
            Say(Who.WrenGrown, "What colour would you call that?"),
            Say(Who.Vantongeren, "I'd call it morning."),
            Nine(Who.WrenGrown, "The builders put lamps out. Look. And there's one cow. Somebody sent a cow ahead."),
            Nine(Who.WrenGrown, "There'll be a row about who gets which hill. There's bound to be. Bring your gloves."),
            Nine(Who.WrenGrown, "It says on the bucket, stand right. It doesn't say what comes after."),
            Sound(Sting.Rise),
            Do("STEP OUT"));
    }
}
