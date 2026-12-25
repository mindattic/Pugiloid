namespace ScrapFighter
{
    /// <summary>
    /// Everything said in the story (RSB-T49), and how each matter is settled. Names, facts and events come from
    /// docs/story-bible.md. Nine never speaks: what Nine does is a Do or a Choose. A speech is never more than three lines
    /// on the screen, about 170 letters. If("opened") and If("kept") lines are only said after that choice.
    /// The ten settlements are in Seasons; the opening, the choice and the endings are here.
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
                Where("THE LONG PATIENCE. TWELVE SHIPS. YEAR FOUR OF TEN."),
                Nine(Who.Wren, "Quick, before they light the drive. That one. Straight up from the bolt, then right a bit."),
                Nine(Who.Wren, "When we set off you had to be shown it. Now you have to be shown the others."),
                Enter(Who.Bettany),
                Say(Who.Bettany, "Is that water going somewhere, or have you just brought it out to see the sights?"),
                Say(Who.Wren, "It's going to the workshop. I'm showing Nine the star."),
                Say(Who.Bettany, "Nine has seen the star."),
                Say(Who.Wren, "Everyone's seen it. Nobody looks."),
                Nine(Who.Bettany, "Harbour's sent its landing terms. The Council's reading them out. Come and hear it standing next to people. It's that sort of news.")),

            At("terms", Place.Gallery, People(Who.Wren, Who.Bettany, Who.Clerk, Who.Abara),
                Where("THE COUNCIL GALLERY"),
                Say(Who.Abara, "This left Harbour two hundred and sixty-one days ago. Whatever they've thought of since, we don't know it yet."),
                Say(Who.Clerk, "\"We have beds, air and food for four thousand in the first year. We ask the others to wait in orbit. It may be ten years.\""),
                Say(Who.Wren, "How many is the others?"),
                Say(Who.Clerk, "Seven thousand three hundred."),
                Say(Who.Bettany, "And how long are the ships good for, once they're there?"),
                Say(Who.Abara, "Six."),
                Say(Who.Wren, "Ten's more than six."),
                Say(Who.Abara, "Yes. We noticed that as well."),
                Say(Who.Abara, "The Council has sat for nine days over who goes first. We can't agree. So we'll do what we do."),
                Say(Who.Clerk, "One season in the Well. Any arc may enter. Whoever wins it sets the landing order, and the rest of us accept it."),
                Nine(Who.Abara, "Eleven arcs have filed a claim. I don't have one from Arc Nine."),
                Say(Who.Bettany, "Nobody sent Arc Nine the form.")),

            At("workshop", Place.Shop, People(Who.Bettany, Who.Ossian, Who.Wren),
                Where("ARC NINE. THE WORKSHOP."),
                Say(Who.Ossian, "There you go. Left wrist, off a bread mixer in Arc Two. You did nineteen years of bread, didn't you? Yes, you did."),
                Say(Who.Wren, "He does this."),
                Nine(Who.Ossian, "There's nothing on ARC-9 the fleet still wants. That's the rule. I've a list of where it all came from, if you like lists."),
                Say(Who.Wren, "You'll be shown the list."),
                Nine(Who.Ossian, "Eye, off the hull. It only sees red, but so does the Well. Ribs, off the reclaimer that failed. Hips, don't ask."),
                Say(Who.Bettany, "Feet?"),
                Say(Who.Ossian, "Loading frame. They're honest feet."),
                Nine(Who.Bettany, "I drove the first scrap fighter there ever was. It taught me two things. Stand right, and the rest is arithmetic."),
                Say(Who.Wren, "That's one thing."),
                Say(Who.Bettany, "Ask me for the other when you've got the first."),
                Nine(Who.Wren, "If we win, do I get to be first off the ship?"),
                Say(Who.Bettany, "If we win, you get to carry the water again on Thursday."),
                Wide,
                Do("PUT YOUR HAND ON THE CRADLE"),
                Nine(Who.Ossian, "There. Now you've met."))
        };

        // ---------------------------------------------------------------- after bout nine

        static Scene Truth => Shut(Ring("9-truth", "VESPER", People(Who.Ossian, Who.Wren, Who.Bettany, Who.Clerk, Who.Sunniva),
            Lights(0.8f),
            Where("THE WELL. THE STANDS ARE EMPTY."),
            Say(Who.Sunniva, "Do you want to tell it, or shall I?"),
            Say(Who.Bettany, "I was winning."),
            Say(Who.Bettany, "Nine had the pump. If I won, Nine kept it. They'd have come for it that night, all of them, with pipe."),
            Say(Who.Bettany, "So I put my hands down."),
            Say(Who.Wren, "On purpose?"),
            Say(Who.Bettany, "I stood wrong, on purpose, for a whole round. It's harder than it sounds."),
            Say(Who.Ossian, "Who knew?"),
            Say(Who.Bettany, "The other Hand. You can feel it through the cradle when somebody lets you. Never said a word, and dead now."),
            Say(Who.Sunniva, "I thought it was me. All that time you didn't come home. I thought I'd done something."),
            Say(Who.Bettany, "You'd have asked me how I lost. You always asked. I couldn't have lied to you, so I stayed at work."),
            Say(Who.Clerk, "I have read one thousand nine hundred and fifteen matters aloud, on the strength of that first one. I should like to sit down."),
            Nine(Who.Sunniva, "It's yours, Nine. Break the seal and all twelve ships have it by the next dark. Leave it, and it's the six of us."),
            Nine(Who.Bettany, "Don't look at me. I've had my turn."),
            new Beat { Kind = BeatKind.Choose, Who = Who.Sunniva, Text = "BREAK THE SEAL|LEAVE IT SHUT" }));

        public static readonly Scene FileOpened = Ring("9-opened", null, People(Who.Thole, Who.Vey, Who.Bettany, Who.Clerk, Who.Lisk, Who.Dray),
            Where("THE WELL. EVERY SEAT TAKEN."),
            Nine(Who.Clerk, "This is the file of the first settlement. I will read all of it, and then I will answer for it."),
            Say(Who.Clerk, "\"In the third round the Hand of Arc Nine lowered her guard, and did not raise it again. She had been ahead.\""),
            Wide,
            Say(Who.Dray, "So it was fixed."),
            Say(Who.Thole, "It was given. There's a difference. I've had to learn it lately."),
            Say(Who.Vey, "I was sixteen that year. Because of that, I got to be seventeen."),
            Say(Who.Lisk, "There are two hundred and twelve cards in this drawer. In that third week I had started a second drawer."),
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
            Where("FOURTEEN MONTHS LATER. THE WELL."),
            Sound(Sting.Signal),
            Say(Who.Clerk, "From Harbour. It is addressed to everyone, so I shall read it to everyone."),
            Say(Who.Harbour, "We heard all of it. The season, and the file."),
            Say(Who.Harbour, "We had room for four thousand."),
            Say(Who.Harbour, "We are building."),
            Wide,
            Say(Who.Wren, "Is that it?"),
            Say(Who.Bettany, "Nine words. I counted. It's all the ones you'd want."),
            Say(Who.Sunniva, "They could have said it at the start."),
            Say(Who.Bettany, "We asked them who. We never asked them how long."),
            Say(Who.Abara, "They want to know what we'll need."),
            Say(Who.Clerk, "They will need to know how many beds."),
            Nine(Who.Abara, "Eleven thousand three hundred. I've been wanting to say that number out loud for over a year."),
            Say(Who.Clerk, "It is settled."),
            Sound(Sting.Settle));

        public static readonly Scene EndKept = Shut(Ring("end-kept", null, People(Who.Bettany, Who.Sunniva, Who.Wren, Who.Clerk),
            Lights(0.85f),
            Where("FOURTEEN MONTHS LATER. THE WELL, AFTER HOURS."),
            Sound(Sting.Signal),
            Say(Who.Clerk, "From Harbour. The Council has it in the morning. I thought somebody else should see it first."),
            Say(Who.Bettany, "\"We had room for four thousand. We are building.\""),
            Say(Who.Wren, "Is that it?"),
            Say(Who.Bettany, "Nine words. I counted. It's all the ones you'd want."),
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

        public static readonly Scene Last = At("last", Place.Hatch, People(Who.WrenGrown, Who.Bettany),
            Where("SIX YEARS ON. LANDER ONE."),
            Nine(Who.WrenGrown, "First in the queue. I've had this place since I was twelve. I used to come down and check it was still there."),
            Say(Who.Vantongeren, "This is your pilot. That was the best landing anyone has ever made on this planet, and I'm told there have been others."),
            Say(Who.Vantongeren, "Mind the light when the door goes up. It's a bigger lamp than you're used to."),
            new Beat { Kind = BeatKind.Open },
            Say(Who.WrenGrown, "What colour would you call that?"),
            Say(Who.Bettany, "I'd call it morning."),
            Say(Who.Vantongeren, "Whenever you're ready, first off."),
            Say(Who.WrenGrown, "After you."),
            Say(Who.Bettany, "Don't be daft. That's your place."),
            Say(Who.WrenGrown, "I know. That's how I can give it away."),
            Say(Who.Bettany, "I'm seventy-seven. I'll be all day on that ramp."),
            Say(Who.WrenGrown, "Then stand right."),
            Say(Who.Bettany, "And the rest is arithmetic. Yes. I'm familiar with it."),
            Leave(Who.Bettany),
            Sound(Sting.Rise),
            Nine(Who.WrenGrown, "Come on, Nine. Bring the bucket."),
            Do("STEP OUT"));
    }
}
