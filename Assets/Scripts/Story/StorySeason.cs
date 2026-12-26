namespace ScrapJockey
{
    /// <summary>
    /// The ten fights on the docket (RSB-T49, RSB-T83), in the order of the roster: what each is for, who has hired Nine, and who drives
    /// for the other side. One jockey and one machine a side, always. Each has the scenes that lead to it, ending with the matter
    /// read aloud in the Well; the scene when it's won; the scene when it's lost; and a short one for the appeal.
    /// What the corner says between rounds is true of the fighter it's said about.
    /// </summary>
    public static partial class StoryScript
    {
        public static readonly Settlement[] Season =
        {
            // ------------------------------------------------------------ 1
            new Settlement
            {
                Fighter = "RIVET", Jockey = Who.Dov, JockeyName = "DOV KESSANY", For = "FOUNDRY APPRENTICES", Client = "THE SALVAGE CREWS",
                House = 0.12f, Matter = "The right to eat in Concourse 7B", Settled = "Anybody may eat in Concourse 7B.",
                Joins = People(Who.Dov), Role = "brings offcuts, by the side door",
                Before = new[]
                {
                    Ring("1-well", "RIVET", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dov),
                        Where("FIGHT FOR: THE RIGHT TO EAT IN CONCOURSE 7B"),
                        Nine(Who.Dov, "You're Nine? The actual Nine? Dov Kessany, Foundry. This is my first one. Sorry. Hello."),
                        Say(Who.Wren, "Did you build that yourself?"),
                        Say(Who.Dov, "Eleven of us did. Only one's allowed to drive it, so we drew straws. I'm still not sure if I won."),
                        Say(Who.Bettany, "One a side. That's the law. It's a straight weld, though."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "There are forty seats in Concourse 7B. The Foundry's apprentices say they have always eaten there."),
                        Say(Who.Clerk, "The salvage crews of Arc Nine say it has the only working soup machine on the deck. They have hired a jockey."),
                        Say(Who.Clerk, "On Friday somebody was hit with a tray."),
                        Say(Who.Bettany, "Two thousand people died of a tray, once. Read the rest, Ines."),
                        Nine(Who.Clerk, "Both sides will accept the result, today, in public. Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("1-after", "RIVET", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dov),
                        Say(Who.Clerk, "It is settled. Anybody may eat in Concourse 7B."),
                        Sound(Sting.Settle),
                        Nine(Who.Dov, "I felt that in my teeth, and I was sitting down. That was brilliant. Am I allowed to say that?"),
                        Say(Who.Clerk, "You are required to shake hands. The rest is up to you."),
                        Do("SHAKE DOV'S HAND", Who.Dov),
                        Nine(Who.Dov, "Will you be there? For the soup? Only there'll be forty seats and ninety of us, and I'd like to sit next to somebody famous."),
                        Say(Who.Wren, "We get paid in soup. It's in the contract."),
                        Nine(Who.Dov, "There's a bin of offcuts behind the Foundry. Good ones. I could bring some over."),
                        Say(Who.Bettany, "Side door."),
                        Say(Who.Dov, "Isn't the front one nearer?"),
                        Say(Who.Bettany, "Yes."),
                        Say(Who.Wren, "She doesn't use the front. Nobody knows why. Who's next?"),
                        Say(Who.Clerk, "The Farms. I believe it concerns a cow."))
                },
                Lost = Ring("1-lost", "RIVET", People(Who.Bettany, Who.Clerk, Who.Dov),
                    Say(Who.Clerk, "It is settled, for now. Concourse 7B is the apprentices'."),
                    Nine(Who.Dov, "Sorry. I mean, I'm not. I won. I've never won. But sorry."),
                    Do("SHAKE DOV'S HAND", Who.Dov),
                    Say(Who.Clerk, "The salvage crews enter an appeal. I have it here. There is soup on it."),
                    Nine(Who.Bettany, "You let him go first. He's nineteen. Nobody should let him go first.")),
                Appeal = Ring("1-appeal", "RIVET", People(Who.Bettany, Who.Clerk, Who.Dov),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Dov, "It's been awful, actually. Forty seats and nobody to look smug at."),
                    Nine(Who.Clerk, "The matter is as it was. Concourse 7B, and who may eat in it."),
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
                Fighter = "AUROCH", Jockey = Who.Thole, JockeyName = "MARGUERITE THOLE", For = "THE FARMS", Client = "THE FOURTH CORRIDOR",
                House = 0.3f, Matter = "The right of way of a cow", Settled = "The cow has right of way. The Farms bring a mop.",
                Joins = People(Who.Thole), Role = "feeds your corner",
                Before = new[]
                {
                    At("2-shop", Place.Shop, People(Who.Dov, Who.Ossian, Who.Bettany, Who.Wren),
                        Where("ARC NINE. THE WORKSHOP."),
                        Say(Who.Dov, "One elbow, hardly used. Some chain. And this. I don't know what this is."),
                        Say(Who.Ossian, "That's half a pump. Hello, half a pump. Where's the rest of you?"),
                        Say(Who.Wren, "Who's paying us this time?"),
                        Say(Who.Ossian, "The Fourth Corridor. Marguerite Thole walks a cow through it twice a day, and it's not a big corridor."),
                        Say(Who.Wren, "Why does she walk it?"),
                        Say(Who.Bettany, "Her mother did. And hers. It's a hundred and twenty years since any of those cows saw a field. Somebody's got to keep them in practice."),
                        Nine(Who.Bettany, "She's slow to anger, and so's the machine. Don't be standing there when it arrives.")),

                    Ring("2-well", "AUROCH", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Thole),
                        Where("FIGHT FOR: THE RIGHT OF WAY OF A COW"),
                        Nine(Who.Thole, "Nine. You'll forgive me if I don't stop and talk. I've a cow due tonight."),
                        Say(Who.Wren, "Is it the cow?"),
                        Say(Who.Thole, "It's always the cow."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Farms walk their cattle through the Fourth Corridor, morning and evening. The people who live there have hired a jockey to stop it."),
                        Say(Who.Clerk, "They mention the smell, the hour, and a carpet. The carpet came from Earth."),
                        Nine(Who.Thole, "She'll never see grass. Nor will her calf. Another hundred and twenty years, then one of them will, and I want it to know how to walk there."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("2-after", "AUROCH", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Thole),
                        Say(Who.Clerk, "It is settled, for the Fourth Corridor. They may name their terms."),
                        Sound(Sting.Settle),
                        Say(Who.Clerk, "They have. It is a short list. \"A mop. And could the children come and see the calf.\""),
                        Say(Who.Thole, "That's all?"),
                        Say(Who.Clerk, "There is a second page. It is a drawing of a cow."),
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
                    Say(Who.Clerk, "It is settled, for now. The cow may pass, and nobody may mention it."),
                    Do("SHAKE THOLE'S HAND", Who.Thole),
                    Say(Who.Wren, "What about the carpet?"),
                    Say(Who.Thole, "I've been trying not to think about the carpet."),
                    Nine(Who.Thole, "I don't mind being asked twice. Sleep first. You look like I feel.")),
                Appeal = Ring("2-appeal", "AUROCH", People(Who.Bettany, Who.Clerk, Who.Thole),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Thole, "I put your side of it to the cow. She thought about it. She thinks about everything like that."),
                    Nine(Who.Clerk, "The matter is as it was. The cow, the corridor, and the carpet."),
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
                Fighter = "FURNACE", Jockey = Who.Dray, JockeyName = "ANSELM DRAY", For = "THE FOUNDRY", Client = "THE DECK 12 NURSERY",
                House = 0.25f, Matter = "Two degrees on the Deck 12 thermostat", Settled = "Twenty-one by day. The Foundry gets a door.",
                Joins = People(Who.Dray), Role = "sleeps now, and builds better for it",
                Before = new[]
                {
                    At("3-shop", Place.Shop, People(Who.Bettany, Who.Ossian, Who.Dov),
                        Where("THE WORKSHOP. LATE."),
                        Say(Who.Dov, "It's the thermostat on Deck 12. The Foundry's night shift sleeps there. So does the nursery."),
                        Say(Who.Ossian, "Not in the same beds."),
                        Say(Who.Dov, "Mr. Dray's lot come off the furnaces boiled. They want it at nineteen. The babies want twenty-one."),
                        Say(Who.Bettany, "How long's this been going on?"),
                        Say(Who.Dov, "My gran used to tell me about it. Somebody broke a man's wrist over that dial in the War."),
                        Nine(Who.Dov, "He's my foreman. He's worked sixteen hours a day since I met him. He's not a bad man. He's just so tired it looks like one.")),

                    Ring("3-well", "FURNACE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dray),
                        Where("FIGHT FOR: TWO DEGREES ON THE DECK 12 THERMOSTAT"),
                        Nine(Who.Dray, "Can we be quick. I'm on at four."),
                        Say(Who.Bettany, "When did you last sleep, Anselm?"),
                        Say(Who.Dray, "What's today?"),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Foundry says Deck 12 shall be kept at nineteen degrees, so that those who work in the heat can sleep out of it."),
                        Say(Who.Clerk, "The nursery says twenty-one. It has paid its jockey in knitting."),
                        Say(Who.Wren, "It's a really good hat."),
                        Nine(Who.Dray, "I've eighty people who lie there and sweat till it's time to get up. I count them when I'm meant to be asleep."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("3-after", "FURNACE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Dray),
                        Say(Who.Clerk, "It is settled. Twenty-one degrees."),
                        Sound(Sting.Settle),
                        Say(Who.Clerk, "The nursery adds something. It has a store room at the cold end of the deck, and no use for it. It would fit eighty bunks."),
                        Say(Who.Dray, "How cold?"),
                        Say(Who.Clerk, "Seventeen."),
                        Say(Who.Dray, "There's been a cold room. All this time. And nobody said."),
                        Say(Who.Bettany, "Did anyone ask, or did you just turn the dial?"),
                        Nine(Who.Dray, "You put me down and it went dark, and I thought, oh, good."),
                        Do("SHAKE DRAY'S HAND", Who.Dray),
                        Say(Who.Dray, "I'll need a door. I can make a door. I'll make it so it doesn't bang."),
                        Say(Who.Wren, "Do you want a hat?"),
                        Say(Who.Dray, "Yes. I think I do."))
                },
                Lost = Ring("3-lost", "FURNACE", People(Who.Bettany, Who.Clerk, Who.Dray),
                    Say(Who.Clerk, "It is settled, for now. Nineteen degrees."),
                    Nine(Who.Dray, "I beat a nursery. I want you to know a man can win a thing and not want it."),
                    Do("SHAKE DRAY'S HAND", Who.Dray),
                    Nine(Who.Dray, "I'm on at four. Appeal it. Please.")),
                Appeal = Ring("3-appeal", "FURNACE", People(Who.Bettany, Who.Clerk, Who.Dray),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Dray, "They've put little coats on them. All in a row. They look at me."),
                    Nine(Who.Clerk, "The matter is as it was. Nineteen, or twenty-one."),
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
                Fighter = "KESTREL", Jockey = Who.Vantongeren, JockeyName = "PILAR VANTONGEREN", For = "THE PREWITT-SUNG FAMILY", Client = "THE BRIDE",
                House = 0.9f, Matter = "Sharie B. Antoine-Desseray's hand in marriage", Settled = "Her hand is her own.",
                Joins = People(Who.Vantongeren, Who.Sharie), Role = "would like it known she fell beautifully",
                Before = new[]
                {
                    At("4-window", Place.Window, People(Who.Wren, Who.Sharie),
                        Where("THE HULL WINDOW. A NEW CLIENT."),
                        Nine(Who.Sharie, "You're the jockey. Good. Sharie B. Antoine-Desseray. I'm being fought over on Thursday, and I'd like to enter."),
                        Say(Who.Wren, "Fought over by who?"),
                        Say(Who.Sharie, "Two dead people, mostly. After the War my grandmother and old Mr. Prewitt-Sung made a peace between their ships."),
                        Say(Who.Sharie, "First daughter of hers to first son of his. They signed it in front of everybody. I'm the first daughter there's been."),
                        Say(Who.Wren, "Did anyone ask you?"),
                        Say(Who.Sharie, "They sent a seating plan."),
                        Say(Who.Wren, "Is he horrible?"),
                        Say(Who.Sharie, "Lucan? No. He's lovely. He sent me a pear. That isn't the point."),
                        Nine(Who.Sharie, "Everybody's hired somebody to win me. I'd like to hire somebody to win me for me. Half now?")),

                    Ring("4-well", "KESTREL", People(Who.Wren, Who.Sharie, Who.Clerk, Who.Vantongeren),
                        Where("FIGHT FOR: SHARIE B. ANTOINE-DESSERAY'S HAND IN MARRIAGE"),
                        Nine(Who.Vantongeren, "Pilar Vantongeren. You'll have heard of me. If you haven't, I can wait while you ask someone."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Prewitt-Sungs hold a treaty, signed and witnessed. They say a promise that ended a war should be kept."),
                        Say(Who.Clerk, "The other claim to Miss Antoine-Desseray's hand is from Miss Antoine-Desseray."),
                        Say(Who.Vantongeren, "Can she do that?"),
                        Say(Who.Clerk, "I have looked. In forty-one years nobody had thought to say she couldn't."),
                        Nine(Who.Vantongeren, "Well, I've been paid, and I'm marvellous, so I'm going to have to try. No hard feelings, darling."),
                        Say(Who.Sharie, "One or two."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("4-after", "KESTREL", People(Who.Wren, Who.Sharie, Who.Clerk, Who.Vantongeren),
                        Say(Who.Clerk, "It is settled. Miss Antoine-Desseray's hand is her own."),
                        Sound(Sting.Settle),
                        Say(Who.Sharie, "Could you read that again?"),
                        Say(Who.Clerk, "Gladly. It is her own."),
                        Say(Who.Vantongeren, "I'd like it written down that Kestrel fell beautifully."),
                        Say(Who.Clerk, "It is not written down."),
                        Do("SHAKE VANTONGEREN'S HAND", Who.Vantongeren),
                        Say(Who.Wren, "What happens to the peace, if nobody gets married?"),
                        Say(Who.Sharie, "I'm going up to row F to ask Lucan if he'd like some soup. In 7B. As a person. We'll see if a war breaks out."),
                        Nine(Who.Vantongeren, "I've never been so pleased to lose. Don't repeat that. I've a name to keep up, and it's a long one."))
                },
                Lost = Ring("4-lost", "KESTREL", People(Who.Sharie, Who.Clerk, Who.Vantongeren),
                    Say(Who.Clerk, "It is settled, for now. The treaty stands. The wedding is on the Sunday."),
                    Nine(Who.Vantongeren, "Thank you. You made me look marvellous. I'd have managed alone, but you lit it well."),
                    Do("SHAKE VANTONGEREN'S HAND", Who.Vantongeren),
                    Say(Who.Sharie, "I've entered an appeal. I wrote it on the back of the seating plan."),
                    Nine(Who.Vantongeren, "Oh, for... Win it, Nine. Go on. I shan't say it twice.")),
                Appeal = Ring("4-appeal", "KESTREL", People(Who.Sharie, Who.Clerk, Who.Vantongeren),
                    Where("THE WELL. ON APPEAL. IT IS SATURDAY."),
                    Nine(Who.Sharie, "There's a cake, Nine. It's got my name on it, and they've spelled it wrong."),
                    Nine(Who.Clerk, "The matter is as it was. Miss Antoine-Desseray's hand, and whose it is."),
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
                Fighter = "STILETTO", Jockey = Who.Mostyn, JockeyName = "DR. IFAN MOSTYN", For = "THE CLINIC", Client = "THE ARC TWO BRASS BAND",
                House = 0.4f, Matter = "A band room next to a hospital ward", Settled = "Thursdays, at four. The ward picks the tunes.",
                Joins = People(Who.Mostyn), Role = "looks in on Bettany",
                Before = new[]
                {
                    At("5-shop", Place.Shop, People(Who.Bettany, Who.Mostyn, Who.Ossian),
                        Where("THE WORKSHOP. EVENING ROUNDS."),
                        Say(Who.Mostyn, "Make a fist. And open. Does that hurt?"),
                        Say(Who.Bettany, "Only when a doctor's holding it."),
                        Say(Who.Mostyn, "That is very common."),
                        Nine(Who.Mostyn, "Good evening, Nine. On Friday I shall try quite hard to knock you down. I did not think that was a reason to miss a patient."),
                        Say(Who.Ossian, "You drive for the Clinic yourself? You could hire somebody."),
                        Say(Who.Mostyn, "I could. But I would be asking them to be hit for my opinion."),
                        Say(Who.Bettany, "It's a brass band, Ifan."),
                        Say(Who.Mostyn, "It is nine cornets and a man called Gerald. You have not heard Gerald.")),

                    Ring("5-well", "STILETTO", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Mostyn),
                        Where("FIGHT FOR: THE BAND ROOM NEXT TO WARD TWO"),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Arc Two Brass Band has met in the same room since the Flotilla left Earth. Its instruments came aboard with the first crew."),
                        Say(Who.Clerk, "Since the War, the room next door has been Ward Two. The Clinic says the sick are to have quiet."),
                        Nine(Who.Mostyn, "I have thirty-one people in there. Some of them will not leave it. I would like the last thing they hear not to be Gerald."),
                        Say(Who.Wren, "Did you ask them?"),
                        Say(Who.Mostyn, "I beg your pardon?"),
                        Say(Who.Wren, "Nothing. It's just what I'd do."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("5-after", "STILETTO", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Mostyn),
                        Say(Who.Clerk, "It is settled. The band may play. It asks what Ward Two would like to hear."),
                        Sound(Sting.Settle),
                        Say(Who.Mostyn, "I went in and asked, while they were carrying me out. I have been their doctor for six years. It did not occur to me."),
                        Say(Who.Wren, "What did they say?"),
                        Say(Who.Mostyn, "That it is the only day they know what day it is. And that they are very fond of Gerald."),
                        Do("SHAKE MOSTYN'S HAND", Who.Mostyn),
                        Nine(Who.Mostyn, "You drop your left shoulder when you are tired. That is advice, not a complaint."),
                        Say(Who.Bettany, "I've told Nine that."),
                        Say(Who.Mostyn, "And your own hands? When you are resting?"),
                        Say(Who.Bettany, "I'll let you know if it ever comes up."),
                        Say(Who.Mostyn, "Yes. I shall look in."))
                },
                Lost = Ring("5-lost", "STILETTO", People(Who.Bettany, Who.Clerk, Who.Mostyn),
                    Say(Who.Clerk, "It is settled, for now. The band is to be silent."),
                    Nine(Who.Mostyn, "Thank you. I am not at all pleased."),
                    Do("SHAKE MOSTYN'S HAND", Who.Mostyn),
                    Nine(Who.Mostyn, "It is very quiet in there now. I can hear every one of them listening to it. Do appeal.")),
                Appeal = Ring("5-appeal", "STILETTO", People(Who.Bettany, Who.Clerk, Who.Mostyn),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Mostyn, "Gerald sent me a card. It was gracious. I was hoping for something I could dislike."),
                    Nine(Who.Clerk, "The matter is as it was. The band, or the quiet."),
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
                Fighter = "CADENCE", Jockey = Who.Lisk, JockeyName = "TEODORA LISK", For = "THE ARCHIVE", Client = "THE ORR FAMILY",
                House = 0.2f, Matter = "One letter in a dead man's name", Settled = "Both spellings, on the one card.",
                Joins = People(Who.Lisk), Role = "has all the names, in order",
                Before = new[]
                {
                    Shut(At("6-names", Place.Well, People(Who.Wren, Who.Lisk),
                        Lights(0.75f),
                        Where("THE WELL. NOBODY'S IN."),
                        Say(Who.Wren, "What's in the drawer?"),
                        Say(Who.Lisk, "The War. Two thousand one hundred and twelve cards. This is the first of nine drawers. You may look. You may not lick your fingers."),
                        Say(Who.Wren, "Where were you?"),
                        Say(Who.Lisk, "Arc Six, the fourth stairwell, holding a door shut. I was twenty-two. When it was over I couldn't let go of the handle."),
                        Say(Who.Wren, "Did you know any of them?"),
                        Say(Who.Lisk, "Card ninety-one."),
                        Say(Who.Wren, "Tomas Orr. He took sugar. Is that usual, to put that on the card?"),
                        Say(Who.Lisk, "No."),
                        Nine(Who.Lisk, "You'll be Nine. The Orrs have hired you to put an H in him. You're on time. I had hoped you wouldn't be."))),

                    Ring("6-well", "CADENCE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Lisk),
                        Where("FIGHT FOR: ONE LETTER IN A DEAD MAN'S NAME"),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Archive's card says Tomas Orr. His family say he was christened Thomas, with an H, and that the Archive has had it wrong for forty-one years."),
                        Say(Who.Clerk, "The Archive says that its cards are not wrong."),
                        Nine(Who.Lisk, "He never used it. He said it was the one letter on the whole ship that did no work. I had it from him."),
                        Say(Who.Bettany, "You never told them you knew him, Teodora."),
                        Say(Who.Lisk, "They didn't ask how I came by the sugar. Read the last part, please, Ines."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("6-after", "CADENCE", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Lisk),
                        Say(Who.Clerk, "It is settled. The card will be changed."),
                        Sound(Sting.Settle),
                        Say(Who.Lisk, "Give me the pen, then. I'll not have somebody else do it."),
                        Say(Who.Clerk, "His sister is in the third row. She asks if you would leave the other one as well. Underneath."),
                        Say(Who.Lisk, "Why would she ask that?"),
                        Say(Who.Clerk, "She says that nobody outside the family knew about the sugar."),
                        Do("SHAKE LISK'S HAND", Who.Lisk),
                        Nine(Who.Lisk, "I set Cadence to a hundred and four beats. Did you count it? It's how fast he used to walk."),
                        Say(Who.Wren, "You could go and sit with her."),
                        Say(Who.Lisk, "In a minute. There's one paper from that year I was told not to index. I have never liked a gap."),
                        Say(Who.Bettany, "Leave it, Teodora."),
                        Say(Who.Lisk, "I only mention it."))
                },
                Lost = Ring("6-lost", "CADENCE", People(Who.Bettany, Who.Clerk, Who.Lisk),
                    Say(Who.Clerk, "It is settled, for now. The card stays as it is."),
                    Say(Who.Lisk, "Good. I thought it would feel like more than that."),
                    Do("SHAKE LISK'S HAND", Who.Lisk),
                    Nine(Who.Lisk, "Come back when you're ready. I keep finding things to say for your side. It's very irritating.")),
                Appeal = Ring("6-appeal", "CADENCE", People(Who.Bettany, Who.Clerk, Who.Lisk),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Lisk, "You're a minute early. I've made a note of it."),
                    Nine(Who.Clerk, "The matter is as it was. One letter."),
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
                Fighter = "CYCLONE", Jockey = Who.Jory, JockeyName = "JORY ESCOTT", For = "HIMSELF", Client = "BRAM ESCOTT",
                House = 0.65f, Matter = "Being four minutes older", Settled = "Bram, by four minutes. He is to stop mentioning it.",
                Joins = People(Who.Jory, Who.Bram), Role = "is the younger, and knows it",
                Before = new[]
                {
                    At("7-window", Place.Window, People(Who.Jory, Who.Bram, Who.Wren),
                        Where("THE HULL WINDOW. TWO SPIN HANDS, ONE BENCH."),
                        Nine(Who.Bram, "I want to hire you to fight my twin."),
                        Say(Who.Jory, "I'm standing right here."),
                        Say(Who.Bram, "I know. I wanted you to see me do it."),
                        Say(Who.Wren, "What's it about?"),
                        Say(Who.Bram, "I'm older. By four minutes."),
                        Say(Who.Jory, "Nobody wrote it down. The lights were out. I'm older."),
                        Say(Who.Wren, "Does it matter?"),
                        Say(Who.Jory, "Not a bit."),
                        Say(Who.Bram, "Eleven years, we've been arguing about it."),
                        Nine(Who.Jory, "He could drive against me himself. He's frightened."),
                        Nine(Who.Bram, "I've seen him drive.")),

                    Ring("7-well", "CYCLONE", People(Who.Wren, Who.Bram, Who.Clerk, Who.Jory),
                        Where("FIGHT FOR: BEING FOUR MINUTES OLDER"),
                        Nine(Who.Clerk, "The matter is this. I will read it as it was given to me."),
                        Say(Who.Clerk, "\"I am.\" That is the whole of Mr. Escott's claim."),
                        Say(Who.Clerk, "\"No, I am.\" That is the other one."),
                        Say(Who.Jory, "It's well put."),
                        Say(Who.Bram, "Yours is just mine with a No on it."),
                        Say(Who.Clerk, "They have asked if they might both drive, and take turns. They may not. One jockey, one machine, one side. That is the oldest rule there is."),
                        Nine(Who.Jory, "When we were small there was one bunk by the window. The elder was to have it. He let me. Every night. And every night he said why."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("7-after", "CYCLONE", People(Who.Wren, Who.Bram, Who.Clerk, Who.Jory),
                        Say(Who.Clerk, "It is settled. Bram Escott is the elder, by four minutes."),
                        Sound(Sting.Settle),
                        Say(Who.Bram, "Ha."),
                        Say(Who.Jory, "Go on, then. Enjoy it."),
                        Say(Who.Bram, "I am. I'm... It's gone very quiet."),
                        Say(Who.Jory, "What are we going to talk about now?"),
                        Do("SHAKE JORY'S HAND", Who.Jory),
                        Say(Who.Wren, "You could argue about who's taller."),
                        Say(Who.Jory, "I am."),
                        Say(Who.Bram, "No, I am."),
                        Say(Who.Clerk, "Please do not file it."))
                },
                Lost = Ring("7-lost", "CYCLONE", People(Who.Bram, Who.Clerk, Who.Jory),
                    Say(Who.Clerk, "It is settled, for now. Jory Escott is the elder."),
                    Say(Who.Jory, "By four minutes. I've always felt it was more."),
                    Do("SHAKE JORY'S HAND", Who.Jory),
                    Nine(Who.Bram, "He's patting me on the head, Nine. He has to reach up to do it. Appeal. Anything.")),
                Appeal = Ring("7-appeal", "CYCLONE", People(Who.Bram, Who.Clerk, Who.Jory),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Bram, "We haven't spoken since."),
                    Nine(Who.Jory, "It's been lovely."),
                    Nine(Who.Clerk, "The matter is as it was. \"I am,\" and \"No, I am.\""),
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
                Fighter = "BULWARK", Jockey = Who.Vey, JockeyName = "HALLORAN VEY", For = "STORES", Client = "ARC TWELVE'S SCHOOL",
                House = 0.55f, Matter = "The last eleven tins of peaches", Settled = "Opened at Turnover. One slice each, for the children.",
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
                        Where("FIGHT FOR: THE LAST PEACHES FROM EARTH"),
                        Nine(Who.Vey, "No."),
                        Say(Who.Wren, "We haven't said anything yet."),
                        Say(Who.Vey, "Saves time."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "Stores holds eleven tins of peaches, put up on Earth a hundred and twenty-one years ago. Arc Twelve's school would like to open them."),
                        Say(Who.Clerk, "The children say that a peach nobody eats is only a tin. They saved up for the jockey."),
                        Nine(Who.Vey, "Six keepers before me. Not one opened that door. I was sixteen in the War. We ate wallpaper. We didn't touch the peaches."),
                        Nine(Who.Vey, "They're not for eating. They're for knowing they're there."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("8-after", "BULWARK", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Vey),
                        Say(Who.Clerk, "It is settled. The peaches will be opened on the day we turn. One slice for every child aboard."),
                        Sound(Sting.Settle),
                        Say(Who.Vey, "Who's to do the slicing?"),
                        Say(Who.Clerk, "You are."),
                        Say(Who.Vey, "Hm."),
                        Do("SHAKE VEY'S HAND", Who.Vey),
                        Say(Who.Vey, "There's ten tins."),
                        Say(Who.Wren, "It said eleven."),
                        Say(Who.Vey, "I was sixteen."),
                        Nine(Who.Vey, "I've written eleven in that book every night for thirty years. Nobody ever looked. That's lighter. That's a good deal lighter."),
                        Say(Who.Bettany, "What did it taste like?"),
                        Say(Who.Vey, "Loud."))
                },
                Lost = Ring("8-lost", "BULWARK", People(Who.Wren, Who.Clerk, Who.Vey),
                    Say(Who.Clerk, "It is settled, for now. The door stays shut."),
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
                    Nine(Who.Clerk, "Peaches."),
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
                Fighter = "VESPER", Jockey = Who.Sunniva, JockeyName = "NAME WITHHELD", For = "THE WATCH", Client = "THE ARCHIVE",
                House = 0.8f, Matter = "A sealed file, forty-one years old", Settled = "The file is Nine's, to open or not.",
                Joins = People(Who.Sunniva), Role = "walks her mother home",
                Before = new[]
                {
                    At("9-shop", Place.Shop, People(Who.Lisk, Who.Clerk, Who.Bettany, Who.Wren),
                        Where("THE WORKSHOP. THE SIDE DOOR."),
                        Nine(Who.Lisk, "I should like to hire you. I have a gap in my index, and I've found out who's sitting on it."),
                        Say(Who.Clerk, "The Watch. Its jockey's name is withheld. That is allowed. I have never cared for it."),
                        Say(Who.Bettany, "What's in the gap?"),
                        Say(Who.Lisk, "A file on the first duel. The one that ended the War."),
                        Lights(0.72f),
                        Say(Who.Wren, "That was yours."),
                        Say(Who.Bettany, "Who found it?"),
                        Say(Who.Clerk, "The name is withheld, Bettany."),
                        Say(Who.Bettany, "I heard you. Is she well?"),
                        Say(Who.Clerk, "She looks tired. She has your chin."),
                        Nine(Who.Bettany, "My daughter. Take the job. She'll wait for you to make the first mistake. I taught her that over breakfast.")),

                    Ring("9-well", "VESPER", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Sunniva),
                        Where("FIGHT FOR: ELEVEN PAGES, SEALED"),
                        Say(Who.Bettany, "Sunniva."),
                        Say(Who.Sunniva, "After. Read it, please."),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Watch holds a sealed file on the first duel. It says the file should stay sealed, for the peace of the Flotilla."),
                        Say(Who.Clerk, "The Archive says people should be allowed to know what their peace is made of. If its jockey wins, its jockey will have the file."),
                        Nine(Who.Sunniva, "I joined the Watch to find out why my mother stopped coming home. It took me nineteen years. It's eleven pages."),
                        Nine(Who.Sunniva, "I could lose this and you'd never be sure. I won't. There's been enough of that."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("9-after", "VESPER", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Sunniva),
                        Say(Who.Clerk, "It is settled. The file passes to Nine, to open or to leave shut."),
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
                Fighter = "SOVEREIGN", Jockey = Who.Abara, JockeyName = "CORIN ABARA", For = "THE COUNCIL", Client = "ARC NINE",
                House = 1f, Matter = "Arc Nine, which the Council would leave behind", Settled = "No ship is left behind. The war doors are.",
                Joins = People(Who.Abara), Role = "turned all twelve of them",
                Before = new[]
                {
                    At("10-gallery", Place.Gallery, People(Who.Bettany, Who.Abara),
                        Where("THE COUNCIL GALLERY. THE NIGHT BEFORE."),
                        Nine(Who.Abara, "It took us a hundred and twenty years to get up to this speed. It'll take the same to stop. We haven't the fuel to stop twelve ships."),
                        Nine(Who.Abara, "We have it for eleven. Yours is the oldest. Everybody aboard her gets a bed on another ship. I've read it forty times, and it's fair."),
                        If(Opened, Say(Who.Abara, "Since the file, they look at me as if I might be the next to put my hands down.")),
                        If(Opened, Say(Who.Bettany, "I'd not recommend it. It's bad for the back.")),
                        If(Kept, Say(Who.Abara, "You came in by the front today. People have been talking of nothing else.")),
                        If(Kept, Say(Who.Bettany, "They want more to do.")),
                        Nine(Who.Abara, "I don't send people to do this for me. I'll be in the cradle myself. If you've a better answer, beat me and give it to me.")),

                    At("10-shop", Place.Shop, People(Who.Dray, Who.Vantongeren, Who.Thole, Who.Wren, Who.Bettany, Who.Vey, Who.Jory, Who.Bram),
                        Where("THE WORKSHOP. LATER THAT NIGHT."),
                        Say(Who.Wren, "Who's hired us?"),
                        Say(Who.Bettany, "We have. First time."),
                        Say(Who.Vey, "Arc Nine weighs forty thousand tonnes. I asked it. That's what has to go."),
                        Say(Who.Wren, "Does it have to be all in one place?"),
                        Say(Who.Dray, "How do you mean?"),
                        Say(Who.Wren, "Well. If everybody left a bit."),
                        Wide,
                        Say(Who.Vey, "A twelfth of forty thousand. Three and a third thousand tonnes a ship. Nobody has that to spare."),
                        Say(Who.Dray, "The war doors."),
                        Say(Who.Jory, "Every corridor's got one. Welded in so we could shut each other out."),
                        Say(Who.Bram, "Solid plate. They weigh more than the corridors do."),
                        Say(Who.Vantongeren, "Nobody's shut one in forty-one years. Nobody's dared take one down, either."),
                        Say(Who.Thole, "I'd get the cow through a good deal easier."),
                        Nine(Who.Bettany, "Write it down before she grows out of it."),
                        Do("WRITE IT ON THE CARD")),

                    Ring("10-well", "SOVEREIGN", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Abara),
                        Where("FIGHT FOR: ARC NINE"),
                        Nine(Who.Clerk, "The matter is this."),
                        Say(Who.Clerk, "The Council says that twelve ships cannot stop, and eleven can. It says Arc Nine should be left to go on without us."),
                        Say(Who.Clerk, "Arc Nine says..."),
                        Say(Who.Clerk, "Excuse me. Arc Nine says we should leave the war doors behind instead. All of them."),
                        Wide,
                        Say(Who.Abara, "Every ship would have to trust the other eleven."),
                        Say(Who.Wren, "Yes."),
                        Say(Who.Bettany, "Look who's standing behind us. They've had some practice, one at a time."),
                        Nine(Who.Abara, "I still have to fight you for it. As hard as I can. If I just agreed, nobody would ever trust it."),
                        Say(Who.Bettany, "No. They wouldn't."),
                        Nine(Who.Clerk, "Jockeys, to your cradles."),
                        Sound(Sting.Bell))
                },
                After = new[]
                {
                    Ring("10-after", "SOVEREIGN", People(Who.Wren, Who.Bettany, Who.Clerk, Who.Abara),
                        Say(Who.Clerk, "It is settled."),
                        Sound(Sting.Settle),
                        Say(Who.Clerk, "I beg your pardon. I have never had to stop before. No ship is left behind. The doors are."),
                        Nine(Who.Abara, "That was all I had. I want it known. I never put my hands down."),
                        Do("SHAKE ABARA'S HAND", Who.Abara),
                        Say(Who.Abara, "The docket's clear, and we've three days left. I'll need everybody who can hold a torch."),
                        Say(Who.Wren, "Do we get paid?"),
                        Say(Who.Bettany, "We were the client. We owe ourselves a fortune."),
                        Nine(Who.Bettany, "Three days. We might even do something about your feet."))
                },
                Lost = Ring("10-lost", "SOVEREIGN", People(Who.Bettany, Who.Clerk, Who.Abara),
                    Say(Who.Clerk, "It is settled, for now. Arc Nine will be left."),
                    Nine(Who.Abara, "I won, and I've just thrown away a ship with my own hands. Don't leave it like this."),
                    Do("SHAKE ABARA'S HAND", Who.Abara),
                    Say(Who.Clerk, "The appeal is already written. I took the liberty.")),
                Appeal = Ring("10-appeal", "SOVEREIGN", People(Who.Bettany, Who.Clerk, Who.Abara),
                    Where("THE WELL. ON APPEAL."),
                    Nine(Who.Abara, "I said I'd sleep on it. I didn't sleep, and I'm still on it."),
                    Nine(Who.Clerk, "The matter is as it was. A ship, or the doors."),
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
