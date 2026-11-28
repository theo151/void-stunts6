using UnityEngine;

namespace VoidStunts
{
    /// <summary>
    /// The people of the Lantern Quarter: nine named characters, each with a three-chapter story told one fare at a time
    /// (chapter N opens at courier tier N), and the regulars — anyone else who hails you from the kerb.
    /// Every passenger has a mood that decides what they love and hate about your driving.
    /// Spot indices refer to DistrictLevel's stops: 0 VINE YARD · 1 NANA'S ROOF · 2 SLURP · 3 CAT CAFÉ · 4 VOIDLINE · 5 LUNAR LOTS ·
    /// 6 DR. VELL'S LAB · 7 KIKI'S PENTHOUSE · 8 CANAL MARKET · 9 BLOSSOM BRIDGE · 10 OVERPASS PARK · 11 THE DRUM · 12 LANTERN PLAZA ·
    /// 13 HILLTOP SHRINE · 14 LANTERN ROW.
    /// </summary>
    public static class Cast
    {
        public enum Mood { Chill, Thrill, Nervous, Hurry, Stream }
        public static readonly string[] MOOD_NAME = { "CHILL", "THRILL-SEEKER", "NERVOUS", "IN A HURRY", "LIVESTREAMING" };
        public static readonly string[] MOOD_HINT = { "EASY FARE", "WANTS AIR AND TRICKS", "KEEP IT SMOOTH · NO JUMPS", "TIGHT CLOCK · PAYS MORE", "TRICKS EARN CHAT TIPS" };

        public class Chapter
        {
            public string title; public int to; public Mood mood; public string cargo;   // cargo id (CourierMode.CARGO) or null
            public string board, good, bad; public string[] chat;
        }
        public class Character
        {
            public string id, name, role; public int home; public PersonLook look; public Chapter[] ch;
        }
        static Color C(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public static readonly Character[] CAST = {
            new Character { id = "nana", name = "NANA OKO", role = "RETIRED STUNT DRIVER", home = 1,
                look = new PersonLook { skin = C("#d9a98a"), hair = C("#eeeae4"), top = C("#5b3a5e"), top2 = C("#e9c9a8"), bottom = C("#2b2a30"), accent = C("#e9738f"), hairStyle = 1, outfit = 7, prop = 1, glasses = 3, brows = 2, idle = 0, height = .86f, build = .95f },
                ch = new[] {
                    new Chapter { title = "SHOPPING, FAST", to = 8, mood = Mood.Thrill, board = "Canal Market, dear. And if you brake for a pigeon, I'm walking.", good = "Forty years since my teeth rattled like that. Lovely. Here, a biscuit.", bad = "My knitting circle drives faster. Half of them are ghosts.",
                        chat = new[] { "I jumped a bus over a bus once. Two buses.", "Faster. I'm not getting any younger, dear." } },
                    new Chapter { title = "THE FLOWER SHOW", to = 12, mood = Mood.Nervous, cargo = "bonsai", board = "My bonsai's in the plaza show. She's two hundred years old. Gently — she bruises.", good = "Not a needle out of place. We'll win. I'll be unbearable about it.", bad = "She looks… rustic. The judges will call it 'brave'.",
                        chat = new[] { "Mind the bumps. She remembers every one.", "I named her Margaret. Don't tell Margaret." } },
                    new Chapter { title = "STILL GOT IT", to = 11, mood = Mood.Thrill, board = "Up the Drum. I rode that wall in '81. I want to see if I've still got it.", good = "Still got it. Tell no one I cried.", bad = "Next time, I'm driving.",
                        chat = new[] { "Lean into it! The wall wants you!", "Ha! There's the old feeling." } } } },
            new Character { id = "kiki", name = "KIKI", role = "STREAMER · 2.1M FOLLOWERS", home = 7,
                look = new PersonLook { skin = C("#f0c9a8"), hair = C("#f3a6c6"), top = C("#d4ff00"), top2 = C("#262a40"), bottom = C("#262a40"), accent = C("#eeece6"), hairStyle = 6, hat = 4, outfit = 1, prop = 2, brows = 3, idle = 4, height = .94f, build = 1.05f },
                ch = new[] {
                    new Chapter { title = "WE'RE LIVE", to = 12, mood = Mood.Stream, board = "We're LIVE, babe! Do something chat will clip!", good = "Chat is SCREAMING. You're my co-host now. Unpaid.", bad = "Chat says you drive like a screensaver.",
                        chat = new[] { "Say hi to chat!", "Chat wants a flip. Chat always wants a flip." } },
                    new Chapter { title = "COURIER CHAOS EP.1", to = 10, mood = Mood.Stream, board = "New series: 'Courier Chaos'. Episode one. No pressure. So much pressure.", good = "Episode one: certified banger. Renewed for a season.", bad = "Episode one is now a 'blooper reel'. Thanks.",
                        chat = new[] { "Someone in chat just tipped you a sandwich emoji.", "Do the thing! The air thing!" } },
                    new Chapter { title = "SEASON FINALE", to = 11, mood = Mood.Stream, board = "Season finale: up the Drum, live, or I unfollow you personally.", good = "Two million people just watched you ride a wall. You're famous. Sorry.", bad = "Finale's cancelled. Chat is holding a funeral.",
                        chat = new[] { "This is the highest my heart rate has ever been on camera.", "Chat's spamming car emojis. That's love." } } } },
            new Character { id = "vell", name = "DR. VELL", role = "SCIENTIST, ALLEGEDLY", home = 6,
                look = new PersonLook { skin = C("#c58f6a"), hair = C("#2b2b2b"), top = C("#3a3f48"), top2 = C("#3fe6c8"), bottom = C("#4a4f57"), accent = C("#3fe6c8"), hairStyle = 7, outfit = 3, prop = 3, glasses = 1, brows = 3, idle = 2, height = 1.06f, build = .88f },
                ch = new[] {
                    new Chapter { title = "THE POTATO PROBLEM", to = 5, mood = Mood.Chill, cargo = "rock", board = "Return this 'moon rock' to Lunar Lots. My analysis says it's a potato. A heavy potato.", good = "Confirmed: potato. Science marches on.", bad = "You chipped the potato. That's a disciplinary matter.",
                        chat = new[] { "The car feels heavier because it is heavier. I measured.", "Don't mind the hum. That's the potato." } },
                    new Chapter { title = "SOMETHING HATCHES", to = 1, mood = Mood.Nervous, cargo = "egg", board = "This egg will hatch into something wonderful or something terrible. Drive accordingly.", good = "It hatched. It's a moth. A huge, polite moth. Thank you.", bad = "It hatched early. It's very upset. So am I.",
                        chat = new[] { "If you hear tapping, keep driving.", "It's warm. Is it supposed to be warm? Don't answer." } },
                    new Chapter { title = "FIELD RESEARCH", to = 14, mood = Mood.Hurry, board = "Lantern Row. I need snacks. For research. Urgent research.", good = "The snacks are crucial to my work. Thank you, field assistant.", bad = "The stall closed. My research is ruined. Ruined.",
                        chat = new[] { "Hypothesis: you can go faster.", "I've calculated our arrival. It's disappointing." } } } },
            new Character { id = "pip", name = "PIP", role = "OWNER, MOCHI CAT CAFÉ", home = 3,
                look = new PersonLook { skin = C("#f2cfb3"), hair = C("#8c5a3c"), top = C("#f3b6c8"), top2 = C("#eeece6"), bottom = C("#eeece6"), accent = C("#5b3a5e"), hairStyle = 0, hat = 6, outfit = 4, prop = 4, brows = 1, idle = 2, height = .9f },
                ch = new[] {
                    new Chapter { title = "BISCUIT'S CHECK-UP", to = 6, mood = Mood.Nervous, cargo = "cat", board = "Biscuit has a check-up. Do NOT wake her. She bites with her whole soul.", good = "She slept the whole way. You have the hands of a saint.", bad = "She's awake. She's judging all of us. Mostly you.",
                        chat = new[] { "She's purring. Don't do anything.", "If she sneezes, pull over and apologise." } },
                    new Chapter { title = "A PARTY FOR BISCUIT", to = 12, mood = Mood.Chill, cargo = "balloons", board = "It's Biscuit's birthday! I have forty balloons. Please don't pop my emotional support balloons.", good = "All the balloons survived! Biscuit will ignore them magnificently.", bad = "Fewer balloons. Biscuit won't notice. I'll notice.",
                        chat = new[] { "We're floating a bit, aren't we?", "Biscuit is four. In cat years she's a tiny empress." } },
                    new Chapter { title = "AN OLD FRIEND", to = 1, mood = Mood.Nervous, cargo = "cat", board = "Biscuit wants to visit Nana Oko. They have a… rivalry. Upright, please.", good = "They're glaring at each other. It's going wonderfully.", bad = "Biscuit has filed a complaint. With me. In the form of a hairball.",
                        chat = new[] { "Nana once beat Biscuit at chess. Biscuit hasn't forgotten.", "Gently. Gently. Gently." } } } },
            new Character { id = "soo", name = "AUNTIE SOO", role = "SLURP DRONE DEPOT", home = 2,
                look = new PersonLook { skin = C("#e6b896"), hair = C("#1a1414"), top = C("#eeece6"), top2 = C("#1c1d20"), bottom = C("#1c1d20"), accent = C("#e3262c"), hairStyle = 1, outfit = 4, prop = 5, brows = 2, idle = 3, height = .88f, build = 1.1f },
                ch = new[] {
                    new Chapter { title = "NOODLE EMERGENCY", to = 4, mood = Mood.Hurry, cargo = "noodles", board = "Two hundred noodles for Voidline, still steaming. My drones are on strike. GO.", good = "Hot! They're hot! You are a better drone than my drones.", bad = "Cold noodles. Somewhere a poet is writing about this.",
                        chat = new[] { "Faster, the steam is leaving!", "My drones unionised. I'm proud of them, but GO." } },
                    new Chapter { title = "THE CRITIC", to = 13, mood = Mood.Hurry, cargo = "noodles", board = "A food critic is eating at the shrine. One bowl. Our whole reputation. No pressure.", good = "Four and a half stars! The half is for you.", bad = "Two stars. The critic called them 'lukewarm and sad'. Like my heart.",
                        chat = new[] { "Don't spill. Don't spill. Don't spill.", "Critics can smell fear. And cold broth." } },
                    new Chapter { title = "DAY OFF", to = 9, mood = Mood.Chill, board = "Take me to Blossom Bridge. Slowly. It's my first day off in eleven years.", good = "The blossoms are out. I might cry. Don't look.", bad = "That was not slow. I am going back to work. Furious.",
                        chat = new[] { "Is this what relaxing feels like? Strange.", "Ooh, look at the lanterns." } } } },
            new Character { id = "rollo", name = "ROLLO", role = "CAPTAIN, THE DRUM CREW", home = 11,
                look = new PersonLook { skin = C("#8a5c42"), hair = C("#d4ff00"), top = C("#1c1d20"), top2 = C("#e8a33d"), bottom = C("#4a4f57"), accent = C("#e8a33d"), hairStyle = 5, outfit = 2, prop = 6, glasses = 2, brows = 2, idle = 1, height = 1.06f, build = 1.15f },
                ch = new[] {
                    new Chapter { title = "TYRE DAY", to = 0, mood = Mood.Thrill, board = "Vine Yard, I need new tyres. Take the scenic route. 'Scenic' means airborne.", good = "Now THAT'S a commute. The crew'll hear about this.", bad = "You drove like my mum. My mum's in the crew, though, so. Actually fair.",
                        chat = new[] { "Hit that hump! Hit it!", "Wheels are optional, mate." } },
                    new Chapter { title = "SCOUTING", to = 10, mood = Mood.Thrill, board = "The Overpass. I'm scouting a new line. Show me what this city can do.", good = "Sick. Sick! We're building a ramp there. Don't tell the council.", bad = "Weak line. We'll find another.",
                        chat = new[] { "Wall ride! Find a wall!", "That's the stuff! Again!" } },
                    new Chapter { title = "INITIATION", to = 11, mood = Mood.Thrill, board = "The crew's waiting up top. You're being initiated. Don't be boring.", good = "Welcome to the crew. You get a jacket. It's on fire. That's normal.", bad = "We'll call that a… practice initiation.",
                        chat = new[] { "The crew's watching. No pressure. Loads of pressure.", "Show 'em!" } } } },
            new Character { id = "gus", name = "GUS", role = "LUNAR LOTS SALESMAN", home = 5,
                look = new PersonLook { skin = C("#efc6a4"), hair = C("#55351f"), top = C("#e8a33d"), top2 = C("#eeece6"), bottom = C("#262a40"), accent = C("#9db9c9"), hairStyle = 2, outfit = 6, prop = 7, glasses = 2, brows = 2, idle = 1, height = 1f, build = 1.12f },
                ch = new[] {
                    new Chapter { title = "A CLOSER", to = 4, mood = Mood.Hurry, board = "Voidline Mutual! I'm about to sell a crater to an insurance company. Floor it.", good = "Sold! They bought the crater. And the view. There's no view.", bad = "They passed. They said the crater was 'just a hole'. Philistines.",
                        chat = new[] { "Ever thought about owning a crater? Low gravity. High resale.", "This car has great energy. Very lunar." } },
                    new Chapter { title = "PREMIUM MOON DUST", to = 8, mood = Mood.Chill, cargo = "balloons", board = "Market. I'm selling balloons filled with genuine moon air. It's air.", good = "Sold out in four minutes. I love this city.", bad = "Popped. That was 'limited edition' moon air.",
                        chat = new[] { "Between us? It's all just air.", "You'd look great in a crater." } },
                    new Chapter { title = "THE BIG ONE", to = 7, mood = Mood.Hurry, board = "Kiki's penthouse. If she mentions Lunar Lots on stream, I retire.", good = "She mentioned us! I can retire! I won't, but I could!", bad = "She mentioned us. As 'that guy who was late'.",
                        chat = new[] { "Do you know how hard it is to get on a stream?", "Go go go go go." } } } },
            new Character { id = "bright", name = "COUNCILLOR BRIGHT", role = "VOIDLINE MUTUAL", home = 4,
                look = new PersonLook { skin = C("#b97f5e"), hair = C("#3a3a3a"), top = C("#2f5d62"), top2 = C("#eeece6"), bottom = C("#2f5d62"), accent = C("#e8a33d"), hairStyle = 2, outfit = 6, prop = 8, brows = 1, idle = 3, height = 1.03f },
                ch = new[] {
                    new Chapter { title = "PERMITS", to = 0, mood = Mood.Hurry, cargo = "docs", board = "Permit papers for the Vine Yard. Signed by noon. It is 11:58.", good = "On time. Your garage may continue to exist. Congratulations.", bad = "Late. The Vine Yard is technically a crime now. Fix it.",
                        chat = new[] { "Time is money. You are spending my money.", "Please observe the speed limit. Within reason. Hurry." } },
                    new Chapter { title = "THE INSPECTION", to = 11, mood = Mood.Nervous, board = "I'm inspecting the Drum for safety. Please drive… safely. Into the Drum.", good = "I have concluded the Drum is unsafe and wonderful. Both boxes ticked.", bad = "I have concluded I want to go home.",
                        chat = new[] { "Is it meant to tilt like this?", "I'd like it on record that I am calm." } },
                    new Chapter { title = "RIBBON CUTTING", to = 13, mood = Mood.Chill, board = "The shrine's new gate opens tonight. I have giant scissors and no dignity.", good = "Ribbon cut. Crowd cheered. One child called me 'the scissor man'. I'll take it.", bad = "The ceremony started without me. They used a normal pair of scissors.",
                        chat = new[] { "Between us, I love this district.", "The lanterns were my idea. Don't fact-check that." } } } },
            new Character { id = "mei", name = "AUNTIE MEI", role = "CANAL MARKET", home = 8,
                look = new PersonLook { skin = C("#e3b08f"), hair = C("#8e8a86"), top = C("#5e6e45"), top2 = C("#d8c7a6"), bottom = C("#4a3a2a"), accent = C("#d8c7a6"), hairStyle = 1, hat = 3, outfit = 7, prop = 9, brows = 0, idle = 0, height = .86f },
                ch = new[] {
                    new Chapter { title = "DUMPLING RUN", to = 3, mood = Mood.Hurry, board = "Cat café, quick quick! They ordered dumplings and the cats are watching.", good = "Good child. Take a dumpling. Take two, you're thin.", bad = "Hmph. Next time I call the drone. The drone is rude but on time.",
                        chat = new[] { "You eat today? You look like you didn't eat.", "Quick quick quick." } },
                    new Chapter { title = "THE RIVAL STALL", to = 2, mood = Mood.Thrill, board = "Slurp Depot. I'm going to tell Soo her broth is thin. Drive like you mean it.", good = "She was speechless. Speechless! Best day of my life.", bad = "I lost my nerve. Don't tell anyone. Especially Soo.",
                        chat = new[] { "Soo and I have been rivals since nineteen-sixty-something.", "Ha! Go faster, I want to arrive dramatic." } },
                    new Chapter { title = "LANTERN NIGHT", to = 13, mood = Mood.Chill, board = "Lantern night at the shrine. I light one every year for my husband. Take your time.", good = "Thank you. He would've liked you. He liked fast drivers.", bad = "We made it. That's what matters. Mostly.",
                        chat = new[] { "He used to drive this road. Badly.", "So many lanterns this year." } } } },
        };

        // ------------------------------------------------------------------ the regulars
        public static readonly string[] FIRST = { "JUNO", "TAM", "ORLA", "BEN", "SAKI", "IKE", "NOOR", "RHYS", "LIN", "MARLO", "ZEE", "OTTO", "FEN", "AMI", "DESH", "COCO", "ROWAN", "YUKI", "PAZ", "BO", "INES", "KOFI", "LULU", "SEB" };
        public static readonly string[] WHO = { "NIGHT-SHIFT NURSE", "LANTERN TECHNICIAN", "BALLOON ARTIST", "VINE GARDENER", "TOURIST", "BARISTA", "DRONE MECHANIC", "STUDENT", "BUSKER", "ARCHITECT", "POSTIE", "RETIRED PILOT", "NOODLE CRITIC", "SKATER", "ROOF FARMER" };

        public static readonly string[][] BOARD = {
            new[] { "Evening! No rush.", "Take me there whenever. Lovely night.", "Hi! Ooh, nice car.", "Just going home. Long day." },                                  // chill
            new[] { "Make it interesting.", "I want to feel something. Go fast.", "Is it true this thing flies?", "Don't you dare take the boring way." },                   // thrill
            new[] { "Please, gently. I get carsick.", "No jumps. I'm begging.", "I've read about you. Gently.", "Smooth, please. My heart is delicate." },                  // nervous
            new[] { "I'm SO late. Go!", "Every second counts!", "Fast, fast, fast!", "Meeting in two minutes. Help." },                                                   // hurry
            new[] { "Say hi to my followers!", "We're live! Be interesting!", "Chat's watching. Do something cool.", "Content time!" },                                     // stream
        };
        public static readonly string[][] GOOD = {
            new[] { "Perfect. Thanks!", "Lovely ride. Have a good night.", "Five stars from me." },
            new[] { "That was AMAZING. Again tomorrow?", "My hair is permanently like this now. Worth it.", "I'm telling everyone." },
            new[] { "I survived! And it was… nice?", "Smoothest ride of my life.", "I didn't need the bag. First time ever." },
            new[] { "Made it! You're a legend!", "With seconds to spare. Bless you.", "Right on time!" },
            new[] { "Chat loved you!", "That clip's going everywhere.", "Followers up, thanks to you." },
        };
        public static readonly string[][] BAD = {
            new[] { "Well. We got here.", "Interesting driving. Bye." },
            new[] { "Yawn. I've had scarier escalators.", "That was the most boring ride of my life." },
            new[] { "I need to lie down. For a week.", "I'm walking home next time. From anywhere." },
            new[] { "Too late. Too late!", "I missed it. Thanks for nothing." },
            new[] { "Chat left.", "Zero clips. Zero." },
        };
        // reactions while riding, by mood: [trick, big air, crash/bail, drift, bored, calm, water]
        public static readonly string[][][] REACT = {
            new[] { new[] { "Ooh!", "Fancy." }, new[] { "Whoa, okay!", "We're airborne!" }, new[] { "Oof.", "Careful!" }, new[] { "Wheee." }, new[] { "Nice night for a drive." }, new[] { "Love the lanterns round here." }, new[] { "Are we… swimming?" } },
            new[] { new[] { "YES!", "Again!", "That's the stuff!", "My spine just applauded." }, new[] { "WE'RE FLYING!", "I can see my house!" }, new[] { "Ha! Felt that one!" }, new[] { "Slide it! Slide it!" }, new[] { "Is this a hearse?", "Floor it!", "Do a flip. Please." }, new[] { "Boring!" }, new[] { "Canal! Classic!" } },
            new[] { new[] { "Was that NECESSARY?", "Why are we upside down?!" }, new[] { "Wheels DOWN!", "I left my stomach back there." }, new[] { "My life flashed before me. It was mostly forms.", "Ow!" }, new[] { "Why is the car sideways?!" }, new[] { "This is… nice actually." }, new[] { "Lovely. Keep it like this." }, new[] { "WATER. WE'RE IN WATER." } },
            new[] { new[] { "No time for tricks!", "Show off later!" }, new[] { "Shortcut! Good!" }, new[] { "Keep going!" }, new[] { "Faster round the corner, yes!" }, new[] { "Tick tock!", "Faster!", "I'm late, I'm LATE." }, new[] { "Go go go." }, new[] { "This is not a shortcut!" } },
            new[] { new[] { "CHAT IS GOING WILD!", "Clip it! Clip it!" }, new[] { "Airtime! Chat loves airtime!" }, new[] { "Chat says 'F'." }, new[] { "Drift content!" }, new[] { "Chat's getting bored…", "Do something!" }, new[] { "Chat's asking if you're okay." }, new[] { "Underwater stream! Iconic!" } },
        };
        public static string Pick(string[] a, System.Random r) => a[r.Next(a.Length)];
    }
}
