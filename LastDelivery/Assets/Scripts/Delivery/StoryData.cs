using System.Collections.Generic;
using UnityEngine;

// All the writing for the shifts in one place: intro cards, orders, resident notes
// and the memory fragment each shift gives. Edit the text here, no scene changes needed.
public enum Weather { Clear, Rain, NeonRain }
public enum OrderKind { Normal, Rush, Fragile }   // final demo: special orders mixed into the later nights

public class OrderInfo
{
    public string houseId;
    public string food;
    public string clue;   // what the player has to spot on the house

    public OrderInfo(string houseId, string food, string clueOverride = null)
    {
        this.houseId = houseId;
        this.food = food;
        clue = clueOverride ?? StoryData.Clue(houseId);
    }
}

public class DayInfo
{
    public string name;
    public string[] intro;          // lines on the intro card (keep it short, < 30 seconds)
    public List<OrderInfo> orders;
    public string goodMemory;       // fragment if most pizzas arrived intact
    public string badMemory;        // fragment if most were crushed
    public string music;            // file in Resources/Audio
    public Color grass;             // camera background
    public Color tint;              // weather overlay on the screen (alpha = strength)
    public int hazardLevel;         // for Yasin's hazards: 1 = calm ... 5 = storm
    public Weather weather;         // rain over the street (WeatherRain)
    public int rainDrops;           // how heavy (0 = default)
    public int startMinutes = 17 * 60;   // clock at the start of the shift (5:00 PM)
    public bool isTutorial;         // the short shift before Monday (see StoryData.Tutorial)
    public int[] tripSizes;         // tutorial only: how many orders she takes on each trip
    public float blackoutX;         // tutorial only, old single street: walking past this x cuts to black (the town uses its bridgeApproach)

    // final demo: the week ramps up, so the first nights are for learning the stack and the story
    public float timerScale = 1f;   // order timers x this (Monday is generous, Friday is tight)
    public float stackScale = 1f;   // how hard the stack is (StackBalance): Monday gentle, Friday harder than ever
    public int rushOrders;          // how many random orders tonight are RUSH (half the time, double the tip)
    public int fragileOrders;       // how many are FRAGILE (a cake: wobbles more, +$6 if it arrives intact)
    public string bedside;          // a voice from her bedside, shown on a black card before tonight's intro
    public bool hillGuard;          // a Doorkeeper guards the bottom of Bell Hill tonight (if June ordered)
    public Vector2 fogExit;         // where the fog on Pine Ave lets her out tonight
    public bool lastOrder;          // Friday: after the regular orders, the last order goes across Mill Bridge
}

public static class StoryData
{
    // ---------------- houses ----------------
    static readonly Dictionary<string, string> clues = new Dictionary<string, string>
    {
        { "nate_1_elm",      "a basketball hoop" },
        { "june_14_elm",     "a vegetable garden" },
        { "dana_7_elm",      "a red scooter out front" },
        { "parks_22_elm",    "kids' bikes on the lawn" },
        { "theo_5_willow",   "band posters in the windows" },
        { "kessler_9_river", "a NO SOLICITING sign" },
        { "rourke_3_river",  "a FOR RENT sign" },
        { "home_12_mill",    "a cactus in the window" },
    };

    public static string Clue(string houseId)
    {
        return clues.TryGetValue(houseId, out string c) ? c : "the right address";
    }

    // default note for each house: { intact, crushed }
    // Final demo: the town is her own head talking. A few of them are cruel even when the pizza is perfect,
    // because it was never about the pizza. June and Theo stay kind (they're the ones really at her bedside).
    static readonly Dictionary<string, string[]> notes = new Dictionary<string, string[]>
    {
        { "nate_1_elm",      new[] { "Perfect, still hot! Come shoot hoops sometime, like old times.",
                                     "Smashed. Again. You used to be good at stuff, you know that?" } },
        { "june_14_elm",     new[] { "Still warm! Just like when you were little and came over every Sunday. :)",
                                     "Oh, honey, don't worry about the box. Come in out of the rain for a minute?" } },
        { "dana_7_elm",      new[] { "Fine. It's fine. Sal only keeps you on because he feels sorry for you.",
                                     "Wow. Good thing your dad isn't around to see this." } },
        { "parks_22_elm",    new[] { "The twins say thank you!! They drew you a picture. (It's a pizza with legs.)",
                                     "We told the twins to be nice to you, because of your dad. Then they saw the pizza." } },
        { "theo_5_willow",   new[] { "You remembered pineapple! Text me back sometime, okay?",
                                     "...you didn't even knock. You never answer anymore." } },
        { "kessler_9_river", new[] { "Hmph. Acceptable. Even an orphan can follow directions, apparently.",
                                     "Of course it's ruined. Nobody ever taught you anything, did they?" } },
        { "rourke_3_river",  new[] { "Good. Now, the rent. Your father isn't here to cover for you anymore.",
                                     "Squashed, like your excuses. Rent is due FRIDAY, orphan or not." } },
        { "home_12_mill",    new[] { "You left the light on for yourself. Why does this door feel so familiar?",
                                     "Nobody answers. The note on the door is in your handwriting." } },
    };

    // the same week again (after the middle ending): the voices get harsher every time around
    static readonly Dictionary<string, string[]> loopNotes = new Dictionary<string, string[]>
    {
        { "nate_1_elm",      new[] { "Still hot. Weird. I figured you'd have quit by now.",
                                     "Same mess, every week. Nobody's even surprised anymore." } },
        { "dana_7_elm",      new[] { "Clean. Don't get used to it. Everyone's waiting for you to fall apart.",
                                     "There it is. You can't even do the one thing you're for." } },
        { "parks_22_elm",    new[] { "Thanks. The twins aren't allowed to talk to you anymore, by the way.",
                                     "Please don't come back here. You scare the kids." } },
        { "kessler_9_river", new[] { "You again. Every week, you again. No parents, no friends, just you on my porch.",
                                     "No parents, no friends, no clue. Get off my porch." } },
        { "rourke_3_river",  new[] { "On time, for once. Shame you're never on time for anything that matters.",
                                     "Nobody's coming to help you, kid. Not anymore." } },
        { "theo_5_willow",   new[] { "You came. I'd almost stopped hoping you would.",
                                     "I stopped waiting for you to answer. I'm sorry. I'm still here." } },
    };

    // notes that only appear on certain days, so the town gets stranger: "houseId|day|intact"
    static readonly Dictionary<string, string> specialNotes = new Dictionary<string, string>
    {
        { "june_14_elm|2|True",      "Thank you, sweetheart. Why do you look so tired? You should rest before Friday." },
        { "june_14_elm|2|False",     "You don't have to keep coming. I know about Friday." },
        { "parks_22_elm|2|True",     "The twins asked why you were outside our window last night. Silly kids." },
        { "kessler_9_river|2|True",  "You again. You've delivered here every day for years. Haven't you?" },
        { "theo_5_willow|3|True",    "I keep calling. It goes straight to voicemail. Where ARE you?" },
        { "theo_5_willow|3|False",   "This isn't real, you know. None of us are." },
        { "nate_1_elm|3|True",       "They closed Mill Bridge for inspection. Something about cracks. Good thing, in this rain." },
        { "june_14_elm|3|True",      "The radio says the river is at flood stage. Stay off Mill Road, sweetheart." },
        { "june_14_elm|3|False",     "Never mind the pizza. The river's almost over the bank. Promise me you'll stay off that bridge." },
        { "rourke_3_river|3|True",   "Your apartment is still empty. Funny. I could have sworn I saw you go in." },
        // Wednesday to Friday at her own place: notes from her dad, who can't have written them. Always kind,
        // even when the pizza is ruined: he's what keeps her going.
        { "home_12_mill|2|True",     "Proud of you, kiddo. Don't work too late. Love, Dad" },
        { "home_12_mill|2|False",    "Rough night? Happens to the best of us, kiddo. You'll get the next one. Love, Dad" },
        { "home_12_mill|3|True",     "Saw the storm coming. Take it slow out there. You're doing better than you think. Love, Dad" },
        { "home_12_mill|3|False",    "One bad pizza doesn't make a bad driver. I've seen you do this a hundred times. Love, Dad" },
        { "home_12_mill|4|True",     "Whatever happens tonight, I'm proud of you. I always was. Love, Dad" },
        { "home_12_mill|4|False",    "Doesn't matter about the box, kiddo. It never did. I'm proud of you. Love, Dad" },
        { "dana_7_elm|3|True",       "Sal says you haven't missed a shift since the funeral. So why does he keep asking me where you are?" },
        { "rourke_3_river|3|False",  "There's a hospital bracelet on your doormat. The name on it is yours." },

        // Friday: everyone knows something she doesn't
        { "june_14_elm|4|True",      "I'll keep the porch light on for you, sweetheart. Come home. Please come home." },
        { "june_14_elm|4|False",     "It doesn't matter about the pizza. Just hold on. Can you hold on for me?" },
        { "theo_5_willow|4|True",    "I'm right here. I've been right here the whole time. Can you hear me?" },
        { "theo_5_willow|4|False",   "Don't go over the bridge. Not tonight. Not again." },
        { "nate_1_elm|4|True",       "The nurses let me bring a basketball. I'm not leaving till you wake up and shoot." },
        { "kessler_9_river|4|True",  "I saw it happen, you know. From my window. The bridge just... folded. I'm sorry." },
        { "rourke_3_river|4|True",   "Forget the rent. Forget all of it. Just wake up, kid." },
        { "parks_22_elm|4|True",     "The twins made you a card. It says GET WELL in very big letters." },
        { "dana_7_elm|4|True",       "Last order's across the bridge. You know which one. Sal saved it for you." },

        // the tutorial shift (day 0): ordinary on purpose, with one or two things that only make sense later
        { "nate_1_elm|0|True",       "Late one tonight, huh? Thanks. Get home safe." },
        { "nate_1_elm|0|False",      "Bit squashed, but hey, it's late. Get home safe." },
        { "dana_7_elm|0|True",       "You're soaked. Sal's really making you do the whole route in this?" },
        { "dana_7_elm|0|False",      "Rough night? You look like you've been out in this for hours." },
        { "june_14_elm|0|True",      "Is that you, sweetheart? Go straight home after this. The river's high tonight." },
        { "theo_5_willow|0|True",    "You came all the way around the pond in this? Text me when you're home. The river's high tonight." },
        { "theo_5_willow|0|False",   "It's fine, really. Just... text me when you're home, okay? The river's high tonight." },
        { "june_14_elm|0|False",     "Oh, honey, don't worry about the box. Just go home. The river's high tonight." },
    };

    // Dad's notes the second time around (and after): he knows she's trying again, and he helps
    static readonly Dictionary<string, string> dadLoopNotes = new Dictionary<string, string>
    {
        { "home_12_mill|2", "You've been here before, kiddo. Take the cake slow and the stack will hold. Love, Dad" },
        { "home_12_mill|3", "Ring the bell before they get close, not after. You're getting better at this. Love, Dad" },
        { "home_12_mill|4", "On the bridge, keep moving. Don't let them touch you. I'll be on the other side either way. Love, Dad" },
    };

    // how many times she's been through the week (0 = first time); the middle ending sends her around again
    public static int Loop => GameState.Get().data.loop;

    // a note that only shows up on one night: these carry the story, so the game highlights them
    public static bool IsSpecialNote(string houseId, int day, bool intact)
    {
        return day > 0 && (specialNotes.ContainsKey(houseId + "|" + day + "|" + intact) || (Loop > 0 && dadLoopNotes.ContainsKey(houseId + "|" + day)));
    }

    // a note from someone who is gone (her dad): the sender shown instead of the resident, and her reaction
    public static string NoteSender(string houseId, int day)
    {
        return houseId == "home_12_mill" && day >= 2 ? "Dad" : null;
    }

    public static string NoteAfterthought(string houseId, int day)
    {
        if (houseId != "home_12_mill" || day != 2) return null;
        return Loop == 0 ? "...Dad's funeral was three weeks ago." : "...three weeks. It still feels like yesterday.";
    }

    // how many nights she kept the warm memory (decides the ending)
    public static int GoodMemories(List<string> fragments)
    {
        if (days == null || builtForLoop != Loop) Build();
        int n = 0;
        foreach (DayInfo d in days) if (fragments.Contains(d.goodMemory)) n++;
        return n;
    }

    // is this fragment one of the warm memories (a night's goodMemory)? the top bar colors them
    public static bool IsWarm(string fragment)
    {
        if (days == null || builtForLoop != Loop) Build();
        foreach (DayInfo d in days) if (d.goodMemory == fragment) return true;
        return false;
    }

    // ---------------- the ending (Friday, halfway across Mill Bridge) ----------------
    public static readonly string[] EndingOpening = {
        "Halfway across, Mill Bridge groans.",
        "The river is right there. Black water with neon on it, and it's rising.",
        "Then the railing is gone, and the road is gone, and the water is very cold.",
        "Then: a white room. A slow, steady beeping.",
    };
    public static readonly string[] EndingWake = {          // 4-5 warm memories
        "Someone is holding her hand.",
        "\"Sweetheart? ...Nurse! Nurse, she's awake!\"",
        "June. Of course it's June. She never left.",
    };
    // the TV in her room, on the Wake ending
    public const string NewsHeader = "CHANNEL 4  ·  BELLRUM EVENING NEWS";
    public const string NewsText = "MILL BRIDGE COLLAPSE: 5 DEAD, 30 INJURED\n\n" +
        "Closed for inspection most of the week, the bridge reopened Friday afternoon. It gave way at 10:52 PM, as the river crested.\n\n" +
        "Among the injured: a pizza delivery driver, 19, pulled from the water. She had been in a coma since.";
    public static readonly string[] EndingWakeAfter = {
        "On the table by the bed: a pizza box from Corner Slice, and a note in June's handwriting.",
        "\"Still warm. Just like when you were little. Welcome back.\"",
    };
    public static readonly string[] EndingStay = {          // 2-3: she stays in Bellrum
        "The beeping doesn't change.",
        "The water is cold, and she's so tired. Then a note, tucked into the rain, in handwriting she knows:",
    };
    // Dad, each time she's sent around again (the middle ending)
    static readonly string[] dadEncouragement = {
        "\"Not yet, kiddo. You're not done. One more week. I know you can do it right.\"   - Dad",
        "\"Again. I know it's hard. I'm right here, the whole time. Keep going.\"   - Dad",
        "\"However many times it takes. I'm not going anywhere. So you don't get to, either.\"   - Dad",
    };
    public static string DadEncouragement(int loop) => dadEncouragement[Mathf.Clamp(loop, 0, dadEncouragement.Length - 1)];
    public const string StayLast = "BELLRUM.  WEDNESDAY, 5:00 PM.";
    public static readonly string[] EndingFade = {          // 0-1: she lets go
        "The beeping slows.",
        "The water isn't cold anymore. Or she can't feel it.",
        "She stops fighting the current.",
        "One last note, in handwriting she knows:",
        "\"One last delivery, kiddo. Bring it home to me. You did good. I've got you.\"   - Dad",
    };
    public const string FadeLast = "In a white room across town, the monitor goes quiet.\n\nJune doesn't let go of her hand.";

    // small, unimportant memories the ghosts on the bridge can take (Friday's last order)
    public static readonly string[] SmallMemories = {
        "the smell of the oven at Corner Slice", "the name of Theo's dog", "the bus route to school",
        "Nate's terrible jump shot", "the song on the shop radio", "June's porch swing creaking",
        "how many stairs up to her apartment", "Sal's worst joke", "the taste of the first slice",
        "the color of her first bike", "the crack in the shop window", "Dana's laugh",
        "the way the bell over the door sounds", "her locker combination", "the twins' names",
    };

    public static string Note(string houseId, int day, bool intact)
    {
        if (Loop > 0 && dadLoopNotes.TryGetValue(houseId + "|" + day, out string dad)) return dad;
        if (specialNotes.TryGetValue(houseId + "|" + day + "|" + intact, out string special)) return special;
        if (Loop > 0 && loopNotes.TryGetValue(houseId, out string[] harsh)) return intact ? harsh[0] : harsh[1];
        if (notes.TryGetValue(houseId, out string[] pair)) return intact ? pair[0] : pair[1];
        return intact ? "Thanks!" : "...";
    }

    // ---------------- days ----------------
    static DayInfo[] days;
    static int builtForLoop = -1;
    static DayInfo tutorial;

    // the shift being played right now (the tutorial shift before Monday, or the saved day)
    public static DayInfo Current
    {
        get
        {
            GameState gs = GameState.Get();
            return gs.inTutorial ? Tutorial : GetDay(gs.data.currentDay);
        }
    }

    // A short late-night shift that plays once, right after New Game. It teaches the loop by doing:
    //   trip 1: one order next door (pick up, walk, deliver)
    //   trip 2: two orders at once, one across the street (stacking, crosswalks, a Shade and the bell)
    //   trip 3: one order across Mill Bridge. Partway down the street it cuts to black, and Monday starts.
    // No explanation on purpose: the player should only slowly work out what that last order was.
    public static DayInfo Tutorial
    {
        get
        {
            if (tutorial != null) return tutorial;
            tutorial = new DayInfo
            {
                name = "Late shift",
                intro = new string[0],
                orders = new List<OrderInfo> {
                    new OrderInfo("nate_1_elm", "Small Cheese"),
                    new OrderInfo("dana_7_elm", "Large Pepperoni"),
                    new OrderInfo("theo_5_willow", "Medium Hawaiian"),
                    new OrderInfo("mill_bridge", "Large Pepperoni", "across Mill Bridge. East, down Main St") },
                tripSizes = new[] { 1, 2, 1 },
                blackoutX = 66f,
                goodMemory = "",
                badMemory = "",
                music = "music_late",            // the late-night tutorial: rain, almost no melody
                grass = new Color(0.10f, 0.16f, 0.22f),
                tint = new Color(0.04f, 0.07f, 0.20f, 0.42f),
                hazardLevel = 1,
                weather = Weather.NeonRain,
                rainDrops = 120,
                startMinutes = 22 * 60 + 40,     // 10:40 PM
                isTutorial = true,
                timerScale = 1.6f, stackScale = 0.7f,   // gentle: it's for learning
            };
            return tutorial;
        }
    }

    public static DayInfo GetDay(int day)
    {
        if (days == null || builtForLoop != Loop) Build();
        return days[Mathf.Clamp(day, 1, 5) - 1];
    }

    // the usual order for each house
    static readonly Dictionary<string, string> foods = new Dictionary<string, string>
    {
        { "nate_1_elm", "Large Pepperoni" }, { "june_14_elm", "Large Veggie, no meat" }, { "dana_7_elm", "Large Pepperoni" },
        { "parks_22_elm", "2 Kids' Cheese" }, { "theo_5_willow", "Medium Hawaiian" }, { "kessler_9_river", "Plain Cheese, extra napkins" },
        { "rourke_3_river", "Meat Lovers" }, { "home_12_mill", "Small Cheese, for one" },
    };

    static List<OrderInfo> Orders(params string[] houseIds)
    {
        List<OrderInfo> list = new List<OrderInfo>();
        foreach (string id in houseIds) list.Add(new OrderInfo(id, foods[id]));
        return list;
    }

    // Final demo: nights get longer (4 -> 9 orders), timers tighter and the stack harder, so Monday and
    // Tuesday are for learning. Friday ends with the last order, across Mill Bridge.
    static void Build()
    {
        builtForLoop = Loop;
        days = new DayInfo[5];

        days[0] = new DayInfo
        {
            name = "Monday",
            intro = new[] { "BELLRUM.  MONDAY, 5:00 PM.",
                            "Three weeks since the funeral. Sal said take all the time you need. She came in anyway.",
                            "Read each order, find the house that matches the clue, and keep the stack steady.",
                            "Every pizza you deliver decides what this town remembers." },
            orders = Orders("nate_1_elm", "parks_22_elm", "dana_7_elm", "theo_5_willow"),   // downtown and the park only
            timerScale = 1.6f, stackScale = 0.75f,
            fogExit = new Vector2(-21f, 32f),       // halfway up Bell Hill
            goodMemory = "Her first day at Corner Slice. Sal let her keep all the tips.",
            badMemory = "Sal's face when she dropped her first order. Not angry. Sorry for her.",
            music = "music_monday",
            grass = new Color(0.42f, 0.66f, 0.31f),
            tint = new Color(1f, 0.95f, 0.7f, 0.05f),
            hazardLevel = 1,
        };

        days[1] = new DayInfo
        {
            name = "Tuesday",
            intro = new[] { "TUESDAY.  CLOUDS OVER BELLRUM.",
                            "Funny... the street feels a little longer today.",
                            "Some of the houses look like they've been here forever. Some look new." },
            orders = Orders("dana_7_elm", "kessler_9_river", "june_14_elm", "rourke_3_river", "theo_5_willow", "parks_22_elm"),
            timerScale = 1.35f, stackScale = 0.85f, rushOrders = 1,
            bedside = "\"It's June, sweetheart. Can you hear me? If you can hear me, squeeze my hand.\"",
            fogExit = new Vector2(-21f, 32f),
            goodMemory = "Riding past Mill Bridge in the sun, before they closed it.",
            badMemory = "An argument on the phone. Whose voice was it?",
            music = "music_tuesday",
            grass = new Color(0.36f, 0.55f, 0.30f),
            tint = new Color(0.35f, 0.38f, 0.45f, 0.18f),
            hazardLevel = 2,
        };

        days[2] = new DayInfo
        {
            name = "Wednesday",
            intro = new[] { "WEDNESDAY.  IT'S STARTING TO RAIN.",
                            "The puddles glow, just a little.",
                            "One of tonight's orders is going to an address you know too well." },
            orders = Orders("theo_5_willow", "june_14_elm", "nate_1_elm", "kessler_9_river", "rourke_3_river", "parks_22_elm", "home_12_mill"),
            timerScale = 1.15f, stackScale = 1f, rushOrders = 1, fragileOrders = 1, hillGuard = true,
            bedside = "\"I told the nurses I'm family. After your mom, and now your dad... somebody has to be. I'll be back tomorrow.\"",
            fogExit = new Vector2(-30f, -41f),      // the far side of Willow Pond
            goodMemory = "Grandma June teaching her to stretch dough. Flour everywhere.",
            badMemory = "A key under the mat of an apartment she won't go back to.",
            music = "music_wednesday",
            grass = new Color(0.27f, 0.42f, 0.30f),
            tint = new Color(0.15f, 0.22f, 0.40f, 0.30f),
            hazardLevel = 3,
            weather = Weather.Rain,
            rainDrops = 80,
        };

        days[3] = new DayInfo
        {
            name = "Thursday",
            intro = new[] { "THURSDAY.  HEAVY RAIN.", "The streets don't stay where you left them." },
            orders = Orders("dana_7_elm", "june_14_elm", "parks_22_elm", "kessler_9_river", "nate_1_elm", "rourke_3_river", "theo_5_willow", "home_12_mill"),
            timerScale = 1f, stackScale = 1.1f, rushOrders = 2, fragileOrders = 1, hillGuard = true,
            bedside = "\"I keep texting you. I know you can't read them. I'm going to keep texting anyway.\"  - T.",
            fogExit = new Vector2(22f, -40f),       // the bottom of Riverside Ln
            goodMemory = "Theo's voicemail: \"Call me back. Please.\"",
            badMemory = "Sirens somewhere across the river.",
            music = "music_thursday",
            grass = new Color(0.20f, 0.32f, 0.30f),
            tint = new Color(0.08f, 0.15f, 0.35f, 0.40f),
            hazardLevel = 4,
            weather = Weather.NeonRain,
            rainDrops = 130,
        };

        days[4] = new DayInfo
        {
            name = "Friday",
            intro = new[] { "FRIDAY.  A GLOWING NEON STORM.", "Last shift. Last delivery.", "Mill Bridge reopened this afternoon. They say it's safe." },
            orders = Orders("june_14_elm", "theo_5_willow", "nate_1_elm", "dana_7_elm", "kessler_9_river", "parks_22_elm", "rourke_3_river", "home_12_mill"),
            timerScale = 0.9f, stackScale = 1.2f, rushOrders = 2, fragileOrders = 2, hillGuard = true,
            bedside = "\"The news won't stop showing the bridge. Please, sweetheart. Just wake up.\"",
            fogExit = new Vector2(38f, 8f),         // Mill Rd, right by the bridge
            goodMemory = "The bridge. The water. She remembers now.",
            lastOrder = true,
            badMemory = "The bridge. Then cold. Then nothing.",
            music = "music_friday",
            grass = new Color(0.12f, 0.18f, 0.28f),
            tint = new Color(0.05f, 0.10f, 0.30f, 0.50f),
            hazardLevel = 5,
            weather = Weather.NeonRain,
            rainDrops = 170,
        };
        // the week again (middle ending): it starts on Wednesday, the nights are shorter, and she knows
        if (builtForLoop > 0)
        {
            days[2].orders = Orders("theo_5_willow", "june_14_elm", "nate_1_elm", "kessler_9_river", "home_12_mill");
            days[3].orders = Orders("dana_7_elm", "june_14_elm", "parks_22_elm", "kessler_9_river", "nate_1_elm", "home_12_mill");
            days[4].orders = Orders("june_14_elm", "theo_5_willow", "nate_1_elm", "dana_7_elm", "kessler_9_river", "home_12_mill");
            days[2].intro = new[] { "WEDNESDAY.  AGAIN.", "She's done this week before. She's sure of it.", "The rain feels colder this time." };
            days[3].intro = new[] { "THURSDAY.  HEAVY RAIN.", "The same streets. The same faces. They don't look at her the same way." };
            days[4].intro = new[] { "FRIDAY.  AGAIN.", "Last shift. Last delivery.", "This time, get across." };
        }
        // Friday ends with the order from the tutorial: the same pizza, the same address, and this time the bridge is open
        days[4].orders.Add(new OrderInfo("mill_bridge", "Large Pepperoni", "across Mill Bridge. East, down Main St"));
    }
}
