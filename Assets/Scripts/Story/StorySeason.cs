namespace ScrapFighter
{
    /// <summary>
    /// The ten settlements (RSB-T49), in the order of the roster. Each has the scenes that lead to it, ending with the
    /// matter read aloud in the Well; the scene when it's won; the scene when it's lost; and a short one for the appeal.
    /// What the corner says between rounds is true of the fighter it's said about.
    /// </summary>
    public static partial class StoryScript
    {
        public static readonly Settlement[] Season =
        {
            // ------------------------------------------------------------ 1
            new Settlement
            {
                Fighter = "RIVET", Hand = Who.Dov, HandName = "DOV KESSANY", For = "FOUNDRY APPRENTICES",
                Matter = "Whether Arc Nine may enter at all", Settled = "Arc Nine may enter.",
                Joins = People(Who.Dov), Role = "brings offcuts, by the side door",
                Before = new[]
                {
                    Ring("1-well", "RIVET", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dov),
                        Where("THE WELL. FIRST MATTER OF THE SEASON."),
                        Nine(Who.Dov, "You're Nine? Dov Kessany, Foundry. I've watched from up there since I was six. Sorry. Hello."),
                        Nine(Who.Dov, "It's nothing against you. The masters said somebody ought to object, and I was standing nearest."),
                        Say(Who.Wren, "Did you build that yourself?"),
                        Say(Who.Dov, "Eleven of us did. It's mostly stair rail."),
                        Say(Who.Bettany, "That's a straight weld."),
                        Say(Who.Dov, "Thank you. Is it really you? Sorry. I'll go and stand over there."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Foundry's apprentices say an arc with no landing claim on file has nothing to fight for, and may not enter the season."),
                        Say(Who.Clerk, "Arc Nine says it was never sent the form."),
                        Nine(Who.Clerk, "Both sides will accept the result today, in public. Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("1-after", "RIVET", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dov),
                        Say(Who.Clerk, "It is settled. Arc Nine may enter."),
                        Sound(Sting.Settle),
                        Nine(Who.Dov, "I felt that in my teeth, and I was sitting down. That was brilliant. Am I allowed to say that?"),
                        Say(Who.Clerk, "You are required to shake hands. The rest is up to you."),
                        Do("SHAKE DOV'S HAND", Who.Dov),
                        Nine(Who.Dov, "There's a bin of offcuts behind the Foundry. Good ones. I could bring some over, next dark."),
                        Say(Who.Bettany, "Side door."),
                        Say(Who.Dov, "Isn't the front one nearer?"),
                        Say(Who.Bettany, "Yes."),
                        Say(Who.Wren, "She doesn't use the front. Nobody knows why. Who's next?"),
                        Say(Who.Clerk, "The Farms. I believe they are bringing a bull."))
                },
                Lost = Ring("1-lost", "RIVET", People(Who.Bettany, Who.Clerk, Who.Dov),
                    Say(Who.Clerk, "It is settled, for now. Arc Nine may not enter."),
                    Nine(Who.Dov, "Sorry. I mean, I'm not. I won. I've never won. But sorry."),
                    Do("SHAKE DOV'S HAND", Who.Dov),
                    Say(Who.Clerk, "Arc Nine enters an appeal. I have it here. It is mostly in crayon."),
                    Nine(Who.Bettany, "You let him go first. He's nineteen. Nobody should let him go first.")),
                Appeal = Ring("1-appeal", "RIVET", People(Who.Bettany, Who.Clerk, Who.Dov),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Dov, "I told the others you'd be back. They've got a cake riding on it. They won't tell me which way."),
                    Nine(Who.Clerk, "The matter is as it was. Arc Nine says, again, that it was never sent the form."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "That robot tells you everything before it does it. So listen."),
                    new CornerLine(Who.Bettany, "Breathe out when you punch. The machine won't notice. You will.")
                }
            },

            // ------------------------------------------------------------ 2
            new Settlement
            {
                Fighter = "AUROCH", Hand = Who.Thole, HandName = "MARGUERITE THOLE", For = "THE FARMS",
                Matter = "The herd, and the air it breathes", Settled = "The herd keeps its air, and lands last.",
                Joins = People(Who.Thole), Role = "feeds your corner",
                Before = new[]
                {
                    At("2-shop", Place.Shop, People(Who.Dov, Who.Ossian, Who.Bettany, Who.Wren),
                        Where("THE WORKSHOP. TWO WEEKS LATER."),
                        Say(Who.Dov, "One elbow, hardly used. Some chain. And this. I don't know what this is."),
                        Say(Who.Ossian, "That's half a pump. Hello, half a pump. Where's the rest of you?"),
                        Say(Who.Wren, "What are the cows for?"),
                        Say(Who.Ossian, "Milk. Muck. Company."),
                        Say(Who.Wren, "Has anyone asked them if they want to land?"),
                        Say(Who.Bettany, "Marguerite Thole has. It's the rest of us she hasn't asked."),
                        Nine(Who.Bettany, "She's slow to anger, and so's the machine. Don't be standing there when it arrives.")),

                    Ring("2-well", "AUROCH", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Thole),
                        Where("THE WELL. SECOND MATTER."),
                        Nine(Who.Thole, "Nine. You'll forgive me if I don't stop and talk. I've a cow due tonight."),
                        Say(Who.Wren, "What are you going to call it?"),
                        Say(Who.Thole, "That depends how this goes."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Farms keep three hundred cattle, bred for a world. The Farms say the herd must land first, while it is strong."),
                        Say(Who.Clerk, "The herd breathes as much as two thousand people. Arc Nine says it should land last, and feed whoever waits with it."),
                        Nine(Who.Thole, "My mother bred them for grass. She never saw any. Nor have I. Nor have they. I'd like it to be somebody's turn."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("2-after", "AUROCH", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Thole),
                        Say(Who.Clerk, "It is settled. The herd lands last. Until then, no one is to touch its air."),
                        Sound(Sting.Settle),
                        Say(Who.Thole, "Last."),
                        Say(Who.Clerk, "Last, and kept."),
                        Nine(Who.Thole, "I'm angry. It takes me a while to get there and a while to get back. Give me your hand while I'm walking."),
                        Do("SHAKE THOLE'S HAND", Who.Thole),
                        Say(Who.Thole, "She had it while we were in there. They shouted it down from the stands. A heifer."),
                        Say(Who.Wren, "What's she called?"),
                        Say(Who.Thole, "Nine."),
                        Say(Who.Bettany, "Good feet?"),
                        Say(Who.Thole, "Four of them."),
                        Nine(Who.Thole, "You'll all eat with us from now on. That child is made of elbows."))
                },
                Lost = Ring("2-lost", "AUROCH", People(Who.Wren, Who.Clerk, Who.Thole),
                    Say(Who.Clerk, "It is settled, for now. The herd lands first."),
                    Do("SHAKE THOLE'S HAND", Who.Thole),
                    Say(Who.Wren, "If the cows go first, what do the people up here eat?"),
                    Say(Who.Thole, "I've been trying not to think about that."),
                    Nine(Who.Thole, "I don't mind being asked twice. Sleep first. You look like I feel.")),
                Appeal = Ring("2-appeal", "AUROCH", People(Who.Bettany, Who.Clerk, Who.Thole),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Thole, "I put your side of it to the cow. She thought about it. She thinks about everything like that."),
                    Nine(Who.Clerk, "The matter is as it was. The herd first, or the herd last."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "When it paws the floor it's coming straight. So don't be straight in front of it."),
                    new CornerLine(Who.Ossian, "Something's loose in the left shoulder. I've told it not now.")
                }
            },

            // ------------------------------------------------------------ 3
            new Settlement
            {
                Fighter = "FURNACE", Hand = Who.Dray, HandName = "ANSELM DRAY", For = "THE FOUNDRY",
                Matter = "Double shifts to finish the landers", Settled = "Eight hours. Arc Nine works the other eight.",
                Joins = People(Who.Dray), Role = "is building landers that come back up",
                Before = new[]
                {
                    At("3-shop", Place.Shop, People(Who.Bettany, Who.Ossian, Who.Dov),
                        Where("THE WORKSHOP. LATE."),
                        Say(Who.Dov, "A man lost his hand on the press line. He'd been on for sixteen hours."),
                        Say(Who.Dov, "He was sitting on the floor and he said, don't stop the line."),
                        Say(Who.Ossian, "Did they stop it?"),
                        Say(Who.Dov, "For eleven minutes."),
                        Say(Who.Bettany, "Whose shift?"),
                        Say(Who.Dov, "Mr. Dray's. He carried him to the Clinic. Then he came back and finished the shift."),
                        Nine(Who.Dov, "He's the one you're fighting. He doesn't like it any more than we do. That's what makes it so horrible.")),

                    Ring("3-well", "FURNACE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dray),
                        Where("THE WELL. THIRD MATTER."),
                        Nine(Who.Dray, "Can we be quick. I'm on at four."),
                        Say(Who.Bettany, "When did you last sleep, Anselm?"),
                        Say(Who.Dray, "What's today?"),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Foundry says the landers will not be ready unless the double shifts stand."),
                        Say(Who.Clerk, "Arc Nine says a lander is not worth a hand. It says no one should work more than eight hours."),
                        Nine(Who.Dray, "Every one we don't finish is two hundred people who don't go. I count them when I'm meant to be asleep."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("3-after", "FURNACE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dray),
                        Say(Who.Clerk, "It is settled. Eight hours. Arc Nine will work the other eight."),
                        Sound(Sting.Settle),
                        Say(Who.Bettany, "Will it?"),
                        Say(Who.Clerk, "It is in your claim. Page two."),
                        Say(Who.Wren, "I do page two."),
                        Say(Who.Dray, "Salvage crews. On my line."),
                        Say(Who.Bettany, "They can cut, they can weld, and they've had lunch."),
                        Nine(Who.Dray, "You put me down and it went dark, and I thought, oh, good."),
                        Do("SHAKE DRAY'S HAND", Who.Dray),
                        Say(Who.Dray, "They're built to go down once, those landers. With the hours, I could make them so they come back up."),
                        Say(Who.Wren, "Why would you want to come back up?"),
                        Say(Who.Dray, "I don't know. It's just better work."))
                },
                Lost = Ring("3-lost", "FURNACE", People(Who.Bettany, Who.Clerk, Who.Dray),
                    Say(Who.Clerk, "It is settled, for now. The double shifts stand."),
                    Nine(Who.Dray, "I want you to know a man can win a thing and not want it."),
                    Do("SHAKE DRAY'S HAND", Who.Dray),
                    Nine(Who.Dray, "I'm on at four. Appeal it. Please.")),
                Appeal = Ring("3-appeal", "FURNACE", People(Who.Bettany, Who.Clerk, Who.Dray),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Dray, "Nobody hurt since. Nobody really awake, either."),
                    Nine(Who.Clerk, "The matter is as it was. Sixteen hours, or eight."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "It hooks, and it leaves itself wide open to do it. Get under and help yourself."),
                    new CornerLine(Who.Dov, "It runs hot. I've worked on it. It has to stop and vent. Wait for that!")
                }
            },

            // ------------------------------------------------------------ 4
            new Settlement
            {
                Fighter = "KESTREL", Hand = Who.Vantongeren, HandName = "PILAR VANTONGEREN", For = "HULL RIGGERS",
                Matter = "Who flies the landers", Settled = "The seats are drawn by lot. The riggers teach.",
                Joins = People(Who.Vantongeren), Role = "is teaching the cook to fly",
                Before = new[]
                {
                    At("4-window", Place.Window, People(Who.Wren, Who.Vantongeren),
                        Where("THE HULL WINDOW. EIGHTH WEEK."),
                        Nine(Who.Vantongeren, "Pilar Vantongeren. You'll have heard of me. If you haven't, I can wait while you ask someone."),
                        Say(Who.Wren, "Have you really been outside?"),
                        Say(Who.Vantongeren, "Four hundred and six times. They're twelve very plain ships, from out there. I do what I can for them."),
                        Say(Who.Wren, "What's it like?"),
                        Say(Who.Vantongeren, "Quiet. Then you hear yourself breathing. Then you notice it's a long way down in every direction."),
                        Say(Who.Vantongeren, "I'd be terrified, if I weren't so good."),
                        Say(Who.Wren, "Could anybody learn it?"),
                        Say(Who.Vantongeren, "Anybody could start.")),

                    Ring("4-well", "KESTREL", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Vantongeren),
                        Where("THE WELL. FOURTH MATTER."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The landers need pilots. The hull riggers say they have trained for it all their lives, and the seats are theirs."),
                        Say(Who.Clerk, "Arc Nine says the seats belong to everyone aboard, and should be drawn by lot."),
                        Nine(Who.Vantongeren, "By lot. So the cook could be landing sixty tonnes in a crosswind. I've nothing against the cook. I've had the soup."),
                        Say(Who.Wren, "Have you ever been in a crosswind?"),
                        Say(Who.Vantongeren, "Nobody has. That's hardly the point. I'd be good in one."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("4-after", "KESTREL", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Vantongeren),
                        Say(Who.Clerk, "It is settled. The seats are drawn by lot. The riggers will teach whoever is drawn."),
                        Sound(Sting.Settle),
                        Say(Who.Vantongeren, "Teach?"),
                        Say(Who.Clerk, "Page two."),
                        Say(Who.Vantongeren, "Is there always a page two?"),
                        Say(Who.Wren, "Yes."),
                        Say(Who.Vantongeren, "I'd like it written down that Kestrel fell beautifully."),
                        Say(Who.Clerk, "It is not written down."),
                        Do("SHAKE VANTONGEREN'S HAND", Who.Vantongeren),
                        Nine(Who.Vantongeren, "Fine. I'll teach the cook. And I've put my own name in for the lot. Eleven times."),
                        Say(Who.Clerk, "Once."),
                        Say(Who.Vantongeren, "Once. In lovely handwriting."))
                },
                Lost = Ring("4-lost", "KESTREL", People(Who.Wren, Who.Clerk, Who.Vantongeren),
                    Say(Who.Clerk, "It is settled, for now. The riggers have the seats."),
                    Nine(Who.Vantongeren, "Thank you. You made me look marvellous. I'd have managed alone, but you lit it well."),
                    Do("SHAKE VANTONGEREN'S HAND", Who.Vantongeren),
                    Say(Who.Wren, "So I can't ever fly one?"),
                    Nine(Who.Vantongeren, "Oh, for... Appeal it, Nine. Go on. I shan't say it twice.")),
                Appeal = Ring("4-appeal", "KESTREL", People(Who.Bettany, Who.Clerk, Who.Vantongeren),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Vantongeren, "I tried losing, in front of the mirror, to be fair to you. It doesn't suit me."),
                    Nine(Who.Clerk, "The matter is as it was. The seats by training, or the seats by lot."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "It hits and it leaves. When it spreads its arms, get down and stay down."),
                    new CornerLine(Who.Wren, "It stops to show off! I counted. It's every time it's hit you twice.")
                }
            },

            // ------------------------------------------------------------ 5
            new Settlement
            {
                Fighter = "STILETTO", Hand = Who.Mostyn, HandName = "DR. IFAN MOSTYN", For = "THE CLINIC",
                Matter = "Whether the sick go first or last", Settled = "The sick are not a place in a queue.",
                Joins = People(Who.Mostyn), Role = "looks in on Bettany",
                Before = new[]
                {
                    At("5-shop", Place.Shop, People(Who.Bettany, Who.Mostyn, Who.Ossian),
                        Where("THE WORKSHOP. EVENING ROUNDS."),
                        Say(Who.Mostyn, "Make a fist. And open. Does that hurt?"),
                        Say(Who.Bettany, "Only when a doctor's holding it."),
                        Say(Who.Mostyn, "That is very common."),
                        Nine(Who.Mostyn, "Good evening, Nine. On Friday I shall try quite hard to knock you down. I did not think that was a reason to miss a patient."),
                        Say(Who.Ossian, "What does the Clinic want out of it?"),
                        Say(Who.Mostyn, "I want the sick to go last. I am their doctor and I am asking for it. You may dislike me now, if you would like to get it over with."),
                        Say(Who.Bettany, "You've got numbers, I suppose."),
                        Say(Who.Mostyn, "I am afraid I have.")),

                    Ring("5-well", "STILETTO", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Mostyn),
                        Where("THE WELL. FIFTH MATTER."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Clinic has six hundred and forty people in its care. Dr. Mostyn says that they should land last."),
                        Say(Who.Clerk, "He says one in nine would not live through the descent, and that Harbour cannot nurse the others."),
                        Say(Who.Clerk, "Arc Nine says no one should be put at the end of a list for being ill."),
                        Nine(Who.Mostyn, "One in nine is seventy-one people. I know what each of them has for breakfast. I told them myself what I would argue here."),
                        Say(Who.Wren, "What did they say?"),
                        Say(Who.Mostyn, "Several of them threw things. I was rather encouraged."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("5-after", "STILETTO", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Mostyn),
                        Say(Who.Clerk, "It is settled. The sick are not a place in a queue. Each goes when they are fit to go, with the people who look after them."),
                        Sound(Sting.Settle),
                        Say(Who.Mostyn, "Page two?"),
                        Say(Who.Clerk, "Page two."),
                        Nine(Who.Mostyn, "I looked for a fair place to put them in the line. For months. It did not occur to me to ask what the line was for."),
                        Do("SHAKE MOSTYN'S HAND", Who.Mostyn),
                        Nine(Who.Mostyn, "You drop your left shoulder when you are tired. That is advice, not a complaint."),
                        Say(Who.Bettany, "I've told Nine that."),
                        Say(Who.Mostyn, "And your own hands? When you are resting?"),
                        Say(Who.Bettany, "I'll let you know if it ever comes up."),
                        Say(Who.Mostyn, "Yes. I shall look in."))
                },
                Lost = Ring("5-lost", "STILETTO", People(Who.Bettany, Who.Clerk, Who.Mostyn),
                    Say(Who.Clerk, "It is settled, for now. The sick land last."),
                    Nine(Who.Mostyn, "Thank you. I am not at all pleased."),
                    Do("SHAKE MOSTYN'S HAND", Who.Mostyn),
                    Nine(Who.Mostyn, "Do appeal. I would very much like to be wrong about this, and I cannot manage it on my own.")),
                Appeal = Ring("5-appeal", "STILETTO", People(Who.Bettany, Who.Clerk, Who.Mostyn),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Mostyn, "I ran the figures again. It is seventy now. Somebody got better."),
                    Nine(Who.Clerk, "The matter is as it was. The sick last, or no last at all."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "It's longer than you are. That's all it's got. Get inside, and it's got nothing."),
                    new CornerLine(Who.Vantongeren, "It sways back, then it jabs. Always. He thinks it's elegant. It is, a bit.")
                }
            },

            // ------------------------------------------------------------ 6
            new Settlement
            {
                Fighter = "CADENCE", Hand = Who.Lisk, HandName = "TEODORA LISK", For = "THE ARCHIVE",
                Matter = "The names of the 212", Settled = "The names go down, and are read aloud there.",
                Joins = People(Who.Lisk), Role = "has all the names, in order",
                Before = new[]
                {
                    Shut(At("6-names", Place.Well, People(Who.Wren, Who.Lisk),
                        Lights(0.75f),
                        Where("THE WELL. NOBODY'S IN."),
                        Say(Who.Wren, "What's in the drawer?"),
                        Say(Who.Lisk, "The Water Year. Two hundred and twelve cards. You may look. You may not lick your fingers."),
                        Say(Who.Wren, "Where were you?"),
                        Say(Who.Lisk, "Arc Six, the fourth stairwell, holding a door shut. I was twenty-two. When it was over I couldn't let go of the handle."),
                        Say(Who.Wren, "Did you know any of them?"),
                        Say(Who.Lisk, "Card ninety-one."),
                        Say(Who.Wren, "Who was it?"),
                        Say(Who.Lisk, "He took sugar. That's on the card. It isn't usual to put that on the card."),
                        Nine(Who.Lisk, "You'll be Nine. You're on time. I had hoped you wouldn't be."))),

                    Ring("6-well", "CADENCE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Lisk),
                        Where("THE WELL. SIXTH MATTER."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Archive keeps the names of the two hundred and twelve. It says they belong to the ships, and should stay with them."),
                        Say(Who.Clerk, "Arc Nine says they should be carried down, and read aloud where there is ground to stand on."),
                        Nine(Who.Lisk, "They died in our corridors, over our water. I will not have them made into a plaque on somebody else's lawn."),
                        Say(Who.Bettany, "You've every right, Teodora."),
                        Say(Who.Lisk, "I know what I have. Read the last part, please, Ines."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("6-after", "CADENCE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Lisk),
                        Say(Who.Clerk, "It is settled. The names go down."),
                        Sound(Sting.Settle),
                        Say(Who.Lisk, "In order."),
                        Say(Who.Clerk, "Of course. In what order?"),
                        Say(Who.Lisk, "The order it happened. People always want alphabetical. It didn't happen alphabetically."),
                        Do("SHAKE LISK'S HAND", Who.Lisk),
                        Nine(Who.Lisk, "I set Cadence to a hundred and four beats. Did you count it? It's how fast he used to walk."),
                        Say(Who.Wren, "Will you read them? When we get there?"),
                        Say(Who.Lisk, "I'd assumed someone younger. Yes. I will."),
                        Say(Who.Lisk, "There's one paper from that year I was told not to index. I have never liked a gap."),
                        Say(Who.Bettany, "Leave it, Teodora."),
                        Say(Who.Lisk, "I only mention it."))
                },
                Lost = Ring("6-lost", "CADENCE", People(Who.Bettany, Who.Clerk, Who.Lisk),
                    Say(Who.Clerk, "It is settled, for now. The names stay with the ships."),
                    Say(Who.Lisk, "Good. I thought it would feel like more than that."),
                    Do("SHAKE LISK'S HAND", Who.Lisk),
                    Nine(Who.Lisk, "Come back when you're ready. I keep finding things to say for your side. It's very irritating.")),
                Appeal = Ring("6-appeal", "CADENCE", People(Who.Bettany, Who.Clerk, Who.Lisk),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Lisk, "You're a minute early. I've made a note of it."),
                    Nine(Who.Clerk, "The matter is as it was. The names go down, or the names stay."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "It punches on the beat. Count along. Then be rude."),
                    new CornerLine(Who.Mostyn, "Block it at the very last moment and it loses its place. I have watched it happen.")
                }
            },

            // ------------------------------------------------------------ 7
            new Settlement
            {
                Fighter = "CYCLONE", Hand = Who.Jory, HandName = "JORY & BRAM ESCOTT", For = "SPIN CREW",
                Matter = "Who stays aboard to stop the spin", Settled = "No one stays alone. Someone comes back for them.",
                Joins = People(Who.Jory, Who.Bram), Role = "still argue about which of them stays",
                Before = new[]
                {
                    At("7-window", Place.Window, People(Who.Jory, Who.Bram, Who.Wren),
                        Where("THE HULL WINDOW. SIXTEENTH WEEK."),
                        Say(Who.Jory, "When the spin stops, everything floats."),
                        Say(Who.Bram, "Everything that isn't tied down."),
                        Say(Who.Jory, "So, mostly soup."),
                        Say(Who.Wren, "Why does it have to stop?"),
                        Say(Who.Bram, "You can't launch a lander off a turning ship."),
                        Say(Who.Jory, "You can. Once."),
                        Say(Who.Bram, "So somebody holds the brake while they go. By hand. From inside."),
                        Say(Who.Wren, "Then how does that person go?"),
                        Say(Who.Jory, "They don't. It's me."),
                        Say(Who.Bram, "It's me."),
                        Nine(Who.Jory, "We've talked it over."),
                        Nine(Who.Bram, "For eleven years.")),

                    Ring("7-well", "CYCLONE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Jory, Who.Bram),
                        Where("THE WELL. SEVENTH MATTER."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "Arc Ten carries the landers. It must stop turning for them to leave, and someone must stay aboard to hold it. The spin crew say one of theirs will."),
                        Say(Who.Clerk, "They say it is their trade, and their choice. Arc Nine says no one is to be left behind alone."),
                        Nine(Who.Jory, "It's only one person."),
                        Nine(Who.Bram, "It's only me."),
                        Say(Who.Jory, "It isn't you."),
                        Say(Who.Clerk, "Which of you is driving?"),
                        Say(Who.Bram, "Me, then him."),
                        Say(Who.Jory, "Then whichever of us is still talking to the other."),
                        Nine(Who.Clerk, "Hand, or Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("7-after", "CYCLONE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Jory, Who.Bram),
                        Say(Who.Clerk, "It is settled. No one stays alone. Whoever holds the brake is fetched."),
                        Sound(Sting.Settle),
                        Say(Who.Jory, "Fetched? By what?"),
                        Say(Who.Bram, "Landers don't come back up."),
                        Say(Who.Wren, "Mr. Dray's do. He's been doing it on his own time. He said it was just better work."),
                        Say(Who.Jory, "They come back up."),
                        Say(Who.Bram, "Say that again."),
                        Say(Who.Jory, "They come back up, Bram."),
                        Do("SHAKE HANDS WITH BOTH OF THEM", Who.Jory),
                        Say(Who.Bram, "I'd packed, you know."),
                        Say(Who.Jory, "You'd packed? To stay?"),
                        Say(Who.Bram, "I'd packed yours. So you'd go."))
                },
                Lost = Ring("7-lost", "CYCLONE", People(Who.Bettany, Who.Clerk, Who.Jory, Who.Bram),
                    Say(Who.Clerk, "It is settled, for now. One of the spin crew stays."),
                    Say(Who.Jory, "Good."),
                    Say(Who.Bram, "Good. Which one?"),
                    Do("SHAKE HANDS WITH BOTH OF THEM", Who.Jory),
                    Nine(Who.Bram, "Would you appeal? We've tossed for it so often, the coin's gone smooth.")),
                Appeal = Ring("7-appeal", "CYCLONE", People(Who.Bettany, Who.Clerk, Who.Jory, Who.Bram),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Jory, "We haven't spoken since."),
                    Nine(Who.Bram, "It's been lovely."),
                    Nine(Who.Clerk, "The matter is as it was. One stays, or no one does."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "Half of that is for show. Watch the shoulders. The fists are lying to you."),
                    new CornerLine(Who.Thole, "Make it miss twice running. It goes giddy, like a calf in a gate.")
                }
            },

            // ------------------------------------------------------------ 8
            new Settlement
            {
                Fighter = "BULWARK", Hand = Who.Vey, HandName = "HALLORAN VEY", For = "STORES",
                Matter = "Whether to open the reserves", Settled = "The doors are opened, and counted aloud.",
                Joins = People(Who.Vey), Role = "counts everything, out loud",
                Before = new[]
                {
                    At("8-shop", Place.Shop, People(Who.Mostyn, Who.Bettany, Who.Ossian),
                        Lights(0.7f),
                        Where("THE WORKSHOP. THREE IN THE MORNING."),
                        Nine(Who.Mostyn, "She fell. She would like me to say that she sat down quickly."),
                        Say(Who.Bettany, "I sat down quickly."),
                        Say(Who.Mostyn, "Nothing is broken. She is seventy-one, and she sleeps four hours a night. I shall sit here until she is tired of me."),
                        Say(Who.Bettany, "That was an hour ago."),
                        Say(Who.Ossian, "I've been working quietly. I dropped one thing. It was the quiet one."),
                        Nine(Who.Bettany, "Halloran Vey won't come to you. He'll stand there like a door. Don't knock. Go for the hinges."),
                        Nine(Who.Bettany, "Eight fights, and you've never once asked me about the front door. I've noticed that. Go to bed.")),

                    Ring("8-well", "BULWARK", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Vey),
                        Where("THE WELL. EIGHTH MATTER."),
                        Nine(Who.Vey, "No."),
                        Say(Who.Wren, "We haven't said anything yet."),
                        Say(Who.Vey, "Saves time."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "Stores keeps the fleet's reserves. It says the doors must stay shut, for the people who will be left in orbit."),
                        Say(Who.Clerk, "Arc Nine says they should be opened now, counted where everyone can hear, and shared by everyone."),
                        Nine(Who.Vey, "Eleven thousand people, four years. Seven thousand people, six. I can't make it ten. I try every night."),
                        Nine(Who.Vey, "I was sixteen in the Water Year. I know what a queue sounds like when it turns."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("8-after", "BULWARK", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Vey),
                        Say(Who.Clerk, "It is settled. The doors open tomorrow at noon. The reserves will be counted, aloud."),
                        Sound(Sting.Settle),
                        Say(Who.Vey, "Who by?"),
                        Say(Who.Clerk, "By you."),
                        Say(Who.Vey, "Hm."),
                        Do("SHAKE VEY'S HAND", Who.Vey),
                        Say(Who.Vey, "There's eleven tins of peaches nobody knows about."),
                        Say(Who.Wren, "Eleven?"),
                        Say(Who.Vey, "Ten."),
                        Nine(Who.Vey, "I never counted the herd. It was never on my list. It goes a good deal further, with a herd."),
                        Say(Who.Bettany, "How much further?"),
                        Say(Who.Vey, "I'll tell you at noon. Aloud."))
                },
                Lost = Ring("8-lost", "BULWARK", People(Who.Wren, Who.Clerk, Who.Vey),
                    Say(Who.Clerk, "It is settled, for now. The doors stay shut."),
                    Say(Who.Vey, "Good."),
                    Do("SHAKE VEY'S HAND", Who.Vey),
                    Say(Who.Wren, "Don't you ever want to look inside?"),
                    Say(Who.Vey, "Every day."),
                    Nine(Who.Vey, "Come back when you like. I'm always in.")),
                Appeal = Ring("8-appeal", "BULWARK", People(Who.Bettany, Who.Clerk, Who.Vey),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Vey, "No."),
                    Say(Who.Clerk, "I have not read the matter yet."),
                    Say(Who.Vey, "Go on, then."),
                    Nine(Who.Clerk, "Open, or shut."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "Leave the face alone. Body, body, body, till that plate comes off."),
                    new CornerLine(Who.Dray, "I made that plate. It's the pins underneath that go. Keep hitting it low.")
                }
            },

            // ------------------------------------------------------------ 9
            new Settlement
            {
                Fighter = "VESPER", Hand = Who.Sunniva, HandName = "NAME WITHHELD", For = "THE WATCH",
                Matter = "A sealed file, forty-one years old", Settled = "The file is Arc Nine's, to open or not.",
                Joins = People(Who.Sunniva), Role = "walks her mother home",
                Before = new[]
                {
                    At("9-shop", Place.Shop, People(Who.Clerk, Who.Bettany, Who.Ossian, Who.Wren),
                        Where("THE WORKSHOP. THE SIDE DOOR."),
                        Say(Who.Clerk, "The Watch has entered. Its Hand's name is withheld. That is allowed. I have never cared for it."),
                        Say(Who.Bettany, "What's the matter?"),
                        Say(Who.Clerk, "A file. It was sealed forty-one years ago. It concerns the first settlement."),
                        Lights(0.72f),
                        Say(Who.Wren, "That was yours."),
                        Say(Who.Bettany, "Who found it?"),
                        Say(Who.Clerk, "The name is withheld, Bettany."),
                        Say(Who.Bettany, "I heard you. Is she well?"),
                        Say(Who.Clerk, "She looks tired. She has your chin."),
                        Say(Who.Wren, "Who has?"),
                        Nine(Who.Bettany, "My daughter. She'll wait for you to make the first mistake. I taught her that over breakfast.")),

                    Ring("9-well", "VESPER", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Sunniva),
                        Where("THE WELL. NINTH MATTER."),
                        Say(Who.Bettany, "Sunniva."),
                        Say(Who.Sunniva, "After. Read it, please."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Watch holds a sealed file on the first settlement. It says the file should stay sealed, for the peace of the fleet."),
                        Say(Who.Clerk, "Arc Nine says people should be allowed to know what their peace is made of. Whoever wins will have the file."),
                        Nine(Who.Sunniva, "I joined the Watch to find out why my mother stopped coming home. It took me nineteen years. It's eleven pages."),
                        Nine(Who.Sunniva, "I could lose this and you'd never be sure. I won't. There's been enough of that."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("9-after", "VESPER", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Sunniva),
                        Say(Who.Clerk, "It is settled. The file passes to Arc Nine, to open or to leave shut."),
                        Sound(Sting.Settle),
                        Nine(Who.Sunniva, "That was a real one. I wanted you to have a real one."),
                        Do("SHAKE SUNNIVA'S HAND", Who.Sunniva),
                        Say(Who.Sunniva, "Hello, Mum."),
                        Say(Who.Bettany, "You've stopped dropping your left."),
                        Say(Who.Sunniva, "I had a good teacher. She left."),
                        Say(Who.Bettany, "Ines, would you send them all home, please? I'd like the room.")),
                    Truth
                },
                Lost = Ring("9-lost", "VESPER", People(Who.Bettany, Who.Clerk, Who.Sunniva),
                    Say(Who.Clerk, "It is settled, for now. The file stays sealed."),
                    Do("SHAKE SUNNIVA'S HAND", Who.Sunniva),
                    Nine(Who.Sunniva, "I was hoping you'd be better than that. I mean it kindly."),
                    Say(Who.Bettany, "Are you eating?"),
                    Say(Who.Sunniva, "Win it, and you can ask me properly.")),
                Appeal = Ring("9-appeal", "VESPER", People(Who.Bettany, Who.Clerk, Who.Sunniva),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Sunniva, "I've read it again. It still says what it says."),
                    Nine(Who.Clerk, "The matter is as it was. Sealed, or not."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "She goes for the hand you used last. So use it to ask her in."),
                    new CornerLine(Who.Bettany, "When the lights go out, do nothing. She can't bear it. She never could.")
                }
            },

            // ------------------------------------------------------------ 10
            new Settlement
            {
                Fighter = "SOVEREIGN", Hand = Who.Abara, HandName = "CORIN ABARA", For = "THE COUNCIL",
                Matter = "The landing order", Settled = "No one lands until everyone can.",
                Joins = People(Who.Abara), Role = "sent your answer to Harbour",
                Before = new[]
                {
                    At("10-gallery", Place.Gallery, People(Who.Bettany, Who.Abara),
                        Where("THE COUNCIL GALLERY. THE NIGHT BEFORE."),
                        Nine(Who.Abara, "Skills first, then lots. No favours. My own name's in the drum with everybody's. I've read it forty times, and it's fair."),
                        Nine(Who.Abara, "And it leaves seven thousand three hundred people up here. I keep looking for the mistake. There isn't one."),
                        If(Opened, Say(Who.Abara, "Since the file, they look at me as if I might be the next to put my hands down.")),
                        If(Opened, Say(Who.Bettany, "I'd not recommend it. It's bad for the back.")),
                        If(Kept, Say(Who.Abara, "You came in by the front today. People have been talking of nothing else.")),
                        If(Kept, Say(Who.Bettany, "They want more to do.")),
                        Nine(Who.Abara, "If you've a better order than mine, then beat me and give it to me. I'm not being polite. I'd be so glad to see it.")),

                    At("10-shop", Place.Shop, People(Who.Dray, Who.Vantongeren, Who.Thole, Who.Wren, Who.Bettany, Who.Vey, Who.Jory, Who.Bram),
                        Where("THE WORKSHOP. LATER THAT NIGHT."),
                        Say(Who.Wren, "I can't do it. Page one's supposed to say who goes first. I've only got page two."),
                        Say(Who.Bettany, "Read us page two."),
                        Say(Who.Wren, "It's only what everybody said."),
                        Say(Who.Dray, "The landers come back up. Six of them do. Give me the time, and all of them will."),
                        Say(Who.Vantongeren, "I've forty people who can fly one. Nine are good. One of the nine is the cook. I don't want to discuss it."),
                        Say(Who.Thole, "The herd feeds whoever's waiting. That was the settling."),
                        Say(Who.Vey, "Stores. Nine years, with the herd. I counted it aloud. Twice, by request."),
                        Say(Who.Jory, "We can stop the spin."),
                        Say(Who.Bram, "And start it again. In turns."),
                        Say(Who.Wren, "So the landers go up and down, and there's food, and nobody gets left."),
                        Say(Who.Wren, "Then why does anyone have to go first?"),
                        Wide,
                        Say(Who.Bettany, "Say that again. Slowly."),
                        Nine(Who.Dray, "Nine. Write it down before she grows out of it."),
                        Do("WRITE IT ON THE CARD")),

                    Ring("10-well", "SOVEREIGN", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Abara),
                        Where("THE WELL. LAST MATTER OF THE SEASON."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Council says: skills first, then lots. Four thousand land. Seven thousand three hundred wait."),
                        Say(Who.Clerk, "Arc Nine says..."),
                        Say(Who.Clerk, "Excuse me. Arc Nine says no one lands until everyone can."),
                        Wide,
                        Say(Who.Abara, "That isn't an order."),
                        Say(Who.Wren, "No. It isn't."),
                        Say(Who.Abara, "Everyone out there would have to give something up."),
                        Say(Who.Bettany, "Look who's standing behind us. They already did, one at a time."),
                        Nine(Who.Abara, "I still have to fight you for it. As hard as I can. If I just agreed, nobody would ever trust it."),
                        Say(Who.Bettany, "No. They wouldn't."),
                        Nine(Who.Clerk, "Hands, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("10-after", "SOVEREIGN", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Abara),
                        Say(Who.Clerk, "It is settled."),
                        Sound(Sting.Settle),
                        Say(Who.Clerk, "I beg your pardon. I have never had to stop before. No one lands until everyone can."),
                        Nine(Who.Abara, "That was all I had. I want it known. I never put my hands down."),
                        Do("SHAKE ABARA'S HAND", Who.Abara),
                        Say(Who.Abara, "All twelve ships go into orbit with everyone aboard, and we wait together. I'll have to tell Harbour."),
                        Say(Who.Wren, "What if they say no?"),
                        Say(Who.Abara, "Then we've fourteen months before we hear it."),
                        Nine(Who.Bettany, "Fourteen months. We might even do something about your feet."))
                },
                Lost = Ring("10-lost", "SOVEREIGN", People(Who.Bettany, Who.Clerk, Who.Abara),
                    Say(Who.Clerk, "It is settled, for now. The Council's order stands."),
                    Nine(Who.Abara, "I won, and there are still seven thousand three hundred people up here. Don't leave it like this."),
                    Do("SHAKE ABARA'S HAND", Who.Abara),
                    Say(Who.Clerk, "The appeal is already written. I took the liberty.")),
                Appeal = Ring("10-appeal", "SOVEREIGN", People(Who.Bettany, Who.Clerk, Who.Abara),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Abara, "I said I'd sleep on it. I didn't sleep, and I'm still on it."),
                    Nine(Who.Clerk, "The matter is as it was. The Council's order, or none."),
                    Sound(Sting.Bell)),
                Corner = new[]
                {
                    new CornerLine(Who.Bettany, "Stand right. You know the rest."),
                    new CornerLine(Who.Sunniva, "It answers with whatever you last landed. So choose what you'd like said back.")
                }
            }
        };
    }
}
