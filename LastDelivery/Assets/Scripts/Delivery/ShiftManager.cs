using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Runs one shift: intro card -> stack orders at Corner Slice -> find each house from its clue
// -> deliver -> read the note -> repeat -> clock out -> Yasin's summary screen (which saves).
//
// Round 2 (Dec 2):
//   - Up to 3 orders per trip. Every press at the counter stacks one more box (taller stack =
//     more sway, but +$ per extra pizza and fewer trips). Orders are handed out in the day's order.
//   - Each order has a time on its slip. Arriving early tips more, late tips less, crushed tips $2.
//   - The tutorial shift (StoryData.Tutorial) plays once after New Game, then cuts to black.
//   - New HUD: top bar (day, clock, memory polaroids, tips, deliveries) that pops when values change,
//     order slips with timers, a bell dial, and a red edge when the stack is about to fall.
//   - ESC / START opens the notebook pause menu (NotebookMenu).
//
// Controls: move with Yasin's player controls, SPACE / ENTER / E or controller A to interact.
// Debug: C or controller Y crushes the pizza, F1 shows enemy states, O opens the save folder.
public class ShiftManager : MonoBehaviour
{
    enum Phase { Intro, Playing, ReadingNote, Leaving, Blackout }

    // one order she's carrying
    class Carried
    {
        public OrderInfo order;
        public HouseVisual house;      // null for the tutorial's last order
        public float promised;         // seconds she has (0 = no timer)
        public float elapsed;
        public int stackSize;          // how many boxes were on the stack when she left with it
        public RectTransform slip;
        public Image timerFill;
        public Text timerText;
        public bool wasLate;
        public Text dirText;           // round 3: live "<- west" / "east ->" on the slip
    }

    public float interactRange = 1.4f;
    public float hintAfterSeconds = 20f;     // the right house's label lights up after this long (was 40, testers got lost)
    public float realSecondsPerGameMinute = 1.5f;

    [Header("Tips (round 2)")]
    public float baseSeconds = 20f;          // every order gets this much time...
    public float secondsPerUnit = 0.45f;     // ...plus this per unit of distance from Corner Slice...
    public float secondsPerExtraOrder = 10f; // ...plus this for each order already on the stack
    public int earlyBonusMax = 6;            // up to +$6 for arriving with lots of time left
    public float lateDollarsPerSecond = 0.25f;   // -$1 every 4 seconds late
    public int minIntactTip = 5;             // an intact pizza never tips less than this
    // stacking bonus per extra pizza: Upgrades.StackBonusPerBox ($2, or $5 with Combo Deal)

    Phase phase;
    DayInfo day;
    bool tutorial;
    int nextOrder;               // next order Corner Slice hands out
    int delivered;
    int intactCount;
    int trip;                    // tutorial: which trip this is
    readonly List<Carried> carried = new List<Carried>();
    float gameMinutes;
    string message = "";
    float messageTimer;
    float noteTimer;
    float bellNagTimer;
    bool bellTipShown, curbTipShown, steadyTipShown, meterTipShown, crosswalkTipShown;
    int lastTips = -1, lastMemories = -1, lastDelivered = -1;
    bool bellWasReady = true;
    Text areaBanner;
    float areaBannerTimer;
    readonly HashSet<string> areasSeen = new HashSet<string>();

    HouseVisual[] houses;
    readonly Dictionary<HouseVisual, Text> labels = new Dictionary<HouseVisual, Text>();
    CornerSlice shop;
    Transform player;
    Rigidbody2D playerBody;
    Behaviour playerMovement;
    StackBalance stack;
    Camera cam;
    PlayerBell bell;
    EnemySpawner spawner;
    NotebookMenu notebook;

    Canvas canvas;
    RectTransform canvasRect;
    GameObject hudRoot;
    Text clockText, tipsText, deliveredText, prompt, controlsText;
    Text noteTitle, noteBody, noteHint, introBody, introHint, marker, bellKey;
    Image[] memoryIcons;
    Image bellDial, bellIcon, dangerEdge, blackout;
    RectTransform slipArea;
    GameObject notePanel, introPanel;

    void Start()
    {
        day = StoryData.Current;
        tutorial = day.isTutorial;
        PizzaStack.Clear();
        Time.timeScale = 1f;
        gameMinutes = day.startMinutes;
        GameState.Get().shiftTips = 0;        // fresh shift: the summary only counts tonight
        GameState.Get().shiftFragment = "";

        cam = Camera.main;
        houses = HouseVisual.All.ToArray();
        shop = CornerSlice.Instance;
        PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
        if (pm != null)
        {
            player = pm.transform;
            playerMovement = pm;
            playerBody = pm.GetComponent<Rigidbody2D>();
            stack = pm.GetComponent<StackBalance>();
        }

        // Shubh: the bell, curb bumps and tonight's faded memories (enemies)
        if (player != null)
        {
            bell = player.GetComponent<PlayerBell>();
            if (bell == null) bell = player.gameObject.AddComponent<PlayerBell>();
            if (player.GetComponent<CurbJolt>() == null) player.gameObject.AddComponent<CurbJolt>();
            if (player.GetComponent<TerrainEffects>() == null) player.gameObject.AddComponent<TerrainEffects>();   // round 4: hill / park
        }
        spawner = new GameObject("Enemies").AddComponent<EnemySpawner>();

        if (cam != null) cam.backgroundColor = day.grass;
        BuildUI();
        Minimap.Create(hudRoot.transform, new Vector2(548, 218), 200f, KnownTargets);   // round 4: the town map in the corner
        TerrainEffects.AreaEntered += OnAreaEntered;
        notebook = NotebookMenu.CreateInGame();
        notebook.leftPageText = NotebookNotes;
        notebook.canOpen = () => phase == Phase.Playing || phase == Phase.ReadingNote || phase == Phase.Intro;
        notebook.showSkipTutorial = tutorial;
        notebook.onSkipTutorial = () => StartCoroutine(Blackout(0.6f));

        Toast.Shown += OnToast;
        AudioManager.PlayMusic(day.music);
        if (tutorial) StartCoroutine(TutorialOpening());
        else ShowIntro();
    }

    void OnDestroy()
    {
        Toast.Shown -= OnToast;
        TerrainEffects.AreaEntered -= OnAreaEntered;
    }

    // enemies and pick-ups announce what they gave you (testers had no idea what defeating one did)
    void OnToast(string text)
    {
        if (phase == Phase.Playing) Flash(text, 3.5f);
    }

    // ---------------- round 4: the whole town ----------------

    // where her orders go, once she's earned the hint (same rule as the glowing house labels)
    List<Vector2> KnownTargets()
    {
        List<Vector2> list = new List<Vector2>();
        foreach (Carried c in carried)
            if (c.house != null && (tutorial || c.elapsed > hintAfterSeconds || OldBellShowing())) list.Add(c.house.DoorPosition);
        return list;
    }

    // a banner when she walks into a new part of town (the first time each shift it says what's different)
    void OnAreaEntered(string area)
    {
        if (areaBanner == null || phase == Phase.Blackout) return;
        string note = "";
        if (!areasSeen.Contains(area))
        {
            areasSeen.Add(area);
            if (area == "Bell Hill") note = "Steep! The stack leans downhill, and the turns throw it around.";
            else if (area == "Willow Pond") note = "Calm here. The stack settles down.";
            else if (area == "Mill Bridge" && TownMap.Instance != null && !TownMap.Instance.BridgeOpen) note = "Closed.";
            else if (area == "???") note = "...";
        }
        areaBanner.text = area.ToUpper() + (note != "" ? "\n<size=18>" + note + "</size>" : "");
        areaBanner.supportRichText = true;
        areaBannerTimer = note != "" ? 4f : 2.2f;
    }

    void UpdateAreaBanner()
    {
        if (areaBanner == null) return;
        if (areaBannerTimer > 0f) areaBannerTimer -= Time.deltaTime;
        float a = Mathf.Clamp01(areaBannerTimer / 0.6f);
        areaBanner.color = new Color(1f, 0.86f, 0.55f, a);
    }

    // walking distance from Corner Slice to the house (the town's streets), or a straight line on the old street
    float DistanceFromShop(HouseVisual house)
    {
        if (TownMap.Instance != null) return TownMap.PathDistanceFromShop(house.DoorPosition);
        return Vector2.Distance(shop.DoorPosition, house.DoorPosition);
    }

    void Update()
    {
        if (NotebookMenu.IsPaused) return;
        UpdateAreaBanner();
        if (GameInput.OpenSaveFolderPressed()) SaveManager.OpenSaveFolder();
        if (GameInput.ToggleStateLabelsPressed()) Enemy.ShowStateLabels = !Enemy.ShowStateLabels;
        if (phase == Phase.Playing) gameMinutes += Time.deltaTime / realSecondsPerGameMinute;
        if (messageTimer > 0) messageTimer -= Time.deltaTime;

        bool interact = GameInput.InteractPressed() && Time.frameCount != NotebookMenu.ClosedFrame;

        switch (phase)
        {
            case Phase.Intro:
                if (interact) StartPlaying();
                break;

            case Phase.Playing:
                foreach (Carried c in carried) c.elapsed += Time.deltaTime;
                if (GameInput.DebugCrushPressed()) PizzaStack.Crush();
                UpdatePlaying(interact);
                if (tutorial) UpdateTutorial();
                else UpdateBellReminder();
                break;

            case Phase.ReadingNote:
                noteTimer += Time.deltaTime;
                if (noteTimer > 0.4f && interact) CloseNote();
                break;
        }

        UpdateHud();
    }

    void LateUpdate()
    {
        UpdateLabels();
    }

    // ---------------- flow ----------------

    void ShowIntro()
    {
        phase = Phase.Intro;
        SetPlayerControl(false);
        introPanel.SetActive(true);
        introBody.text = string.Join("\n\n", day.intro);
        introHint.text = "Press " + GameInput.InteractName + " to start your shift";
    }

    void StartPlaying()
    {
        introPanel.SetActive(false);
        SetPlayerControl(true);
        AudioManager.Play("start");
        phase = Phase.Playing;
    }

    void UpdatePlaying(bool interact)
    {
        bool allHandedOut = nextOrder >= day.orders.Count;

        if (NearShop())
        {
            if (carried.Count == 0 && allHandedOut)
            {
                SetPrompt("Press " + GameInput.InteractName + " to clock out");
                if (interact) EndShift();
            }
            else if (CanTakeMore())
            {
                SetPrompt(carried.Count == 0
                    ? "Press " + GameInput.InteractName + " to pick up an order"
                    : "Press " + GameInput.InteractName + " to stack another order (" + (carried.Count + 1) + "/" + Mathf.Min(TripLimit(), carried.Count + day.orders.Count - nextOrder) + ")   +$" + Upgrades.StackBonusPerBox + " each, but wobblier");
                if (interact) TakeOrder();
            }
            else SetPrompt(PizzaStack.Crushed ? "The stack is crushed... deliver what's left first." : "Go deliver your orders!");
            return;
        }

        HouseVisual near = NearestHouse();
        if (near != null && carried.Count > 0)
        {
            SetPrompt(near.displayName + "  -  press " + GameInput.InteractName + " to deliver");
            if (interact) TryDeliver(near);
            return;
        }

        if (carried.Count == 0)
            SetPrompt(allHandedOut ? "That's every order. Head back to Corner Slice to clock out." : "Head back to Corner Slice for the next order");
        else
            SetPrompt(PizzaStack.Crushed ? "The pizza is crushed... deliver it anyway." : "");
    }

    int TripLimit()
    {
        if (tutorial && day.tripSizes != null && trip < day.tripSizes.Length) return day.tripSizes[trip];
        return PizzaStack.MaxBoxes;
    }

    bool CanTakeMore()
    {
        if (nextOrder >= day.orders.Count) return false;
        if (carried.Count == 0) return true;               // empty hands: always allowed, even after a crushed trip
        if (PizzaStack.Crushed) return false;              // can't stack onto a crushed pile
        if (tutorial && day.orders[nextOrder].houseId == "mill_bridge") return false;   // the last order goes alone
        return carried.Count < TripLimit();
    }

    void TakeOrder()
    {
        OrderInfo o = day.orders[nextOrder++];
        bool first = carried.Count == 0;
        if (first)
        {
            if (tutorial && delivered > 0) trip++;
            PizzaStack.PickUp();
            AudioManager.Play("pickup");
        }
        else PizzaStack.AddOne();   // StackBalance plays the sound and jolts the stack

        HouseVisual house = FindHouse(o.houseId);
        float promised = 0f;
        if (house != null && shop != null)
            promised = (baseSeconds + DistanceFromShop(house) * secondsPerUnit + secondsPerExtraOrder * carried.Count) * Upgrades.TimerMultiplier;

        Carried c = new Carried { order = o, house = house, promised = promised };
        carried.Add(c);
        foreach (Carried k in carried) k.stackSize = carried.Count;
        BuildSlip(c);
        LayoutSlips();

        if (tutorial) OnTutorialPickup(o);
        else if (first && !meterTipShown && GameState.Get().data.currentDay <= 2)
        {
            // a tester kept crushing pizzas because she didn't know the bar over her head was the balance meter
            meterTipShown = true;
            Flash("The bar over your head is the stack's balance. Keep the white mark in the green, hold " + PlayerControls.SteadyName + " to steady.", 7f);
        }
    }

    void TryDeliver(HouseVisual house)
    {
        Carried match = carried.Find(c => c.house == house);
        if (match == null)
        {
            AudioManager.Play("wrong");
            Flash("None of your orders go here. Check your slips.");
            return;
        }

        if (Doorkeeper.IsGuarding(house.houseId))
        {
            AudioManager.Play("door_blocked");
            Flash("Something is guarding the door... ring your bell (" + GameInput.BellName + ")!");
            return;
        }

        bool intact = !PizzaStack.Crushed;
        int tip = TipFor(match, intact, out string why);
        GameState gs = GameState.Get();
        gs.RecordDelivery(house.houseId, intact, "", tip);   // the shift's fragment is given at clock out
        PizzaStack.Deliver();
        if (intact) intactCount++;
        delivered++;
        carried.Remove(match);
        if (match.slip != null) Destroy(match.slip.gameObject);
        LayoutSlips();

        FloatingUIText.Spawn(hudRoot.transform, "+$" + tip + "  " + why, new Vector2(420, 280), intact ? UIHelper.WarmLight : UIHelper.Cold, 20);
        StartCoroutine(DeliverySounds(intact));
        ShowNote(house, intact);
    }

    int TipFor(Carried c, bool intact, out string why)
    {
        if (!intact) { why = "crushed"; return GameState.TipsCrushed; }
        int tip = GameState.TipsIntact + Upgrades.IntactBonus;
        why = Upgrades.IntactBonus > 0 ? "regulars" : "";
        if (c.promised > 0f)
        {
            float left = c.promised - c.elapsed;
            if (left >= 0f) { tip += Mathf.RoundToInt(earlyBonusMax * left / c.promised); why += (why == "" ? "" : ", ") + "on time"; }
            else { tip = Mathf.Max(minIntactTip, tip - Mathf.FloorToInt(-left * lateDollarsPerSecond * Upgrades.LatePenaltyMultiplier)); why += (why == "" ? "" : ", ") + "late"; }
        }
        if (c.stackSize > 1)
        {
            tip += Upgrades.StackBonusPerBox * (c.stackSize - 1);
            why += (why == "" ? "" : ", ") + "stacked x" + c.stackSize;
        }
        return tip;
    }

    IEnumerator DeliverySounds(bool intact)
    {
        AudioManager.Play("knock");
        yield return new WaitForSeconds(0.45f);
        AudioManager.Play(intact ? "deliver_good" : "deliver_bad");
        yield return new WaitForSeconds(0.5f);
        AudioManager.Play("note");
    }

    void ShowNote(HouseVisual house, bool intact)
    {
        phase = Phase.ReadingNote;
        noteTimer = 0f;
        SetPlayerControl(false);
        SetPrompt("");
        notePanel.SetActive(true);
        noteTitle.text = "NOTE FROM " + house.residentName.ToUpper() + ":";
        int noteDay = tutorial ? 0 : GameState.Get().data.currentDay;
        noteBody.text = StoryData.Note(house.houseId, noteDay, intact);
        noteHint.text = (intact ? "The memory gets stronger." : "The memory starts to fade...") +
                        "      " + GameInput.InteractName + " to continue";
        noteHint.color = intact ? new Color(1f, 0.78f, 0.35f) : new Color(0.66f, 0.74f, 1f);
    }

    void CloseNote()
    {
        notePanel.SetActive(false);
        SetPlayerControl(true);
        phase = Phase.Playing;
    }

    void EndShift()
    {
        phase = Phase.Leaving;
        GameState gs = GameState.Get();
        bool goodShift = intactCount * 2 >= day.orders.Count;
        gs.AddMemoryFragment(goodShift ? day.goodMemory : day.badMemory);
        AudioManager.Play("clockout");
        SceneManager.LoadScene(SceneNames.Summary);
    }

    // ---------------- tutorial shift ----------------

    IEnumerator TutorialOpening()
    {
        phase = Phase.Playing;
        blackout.color = Color.black;
        SetPlayerControl(true);
        float t = 0f;
        while (t < 1.5f)
        {
            t += Time.deltaTime;
            blackout.color = new Color(0f, 0f, 0f, 1f - t / 1.5f);
            yield return null;
        }
        blackout.color = Color.clear;
    }

    void OnTutorialPickup(OrderInfo o)
    {
        if (trip == 0 && !steadyTipShown)
        {
            steadyTipShown = true;
            Flash("The orange arrow shows the house. Hold " + PlayerControls.SteadyName + " if the stack starts to lean.", 10f);
        }
        // trip 2: one faded memory waits between Corner Slice and the house across the street
        if (trip == 1 && carried.Count == 1 && spawner != null)
            spawner.SpawnAt(EnemyKind.Shade, TownMap.Data != null ? TownMap.Data.tutorialShade.V : new Vector2(15f, -0.6f));
    }

    void UpdateTutorial()
    {
        // trip 2: teach stacking at the counter
        if (trip == 1 && carried.Count == 1 && CanTakeMore() && NearShop() && messageTimer <= 0f)
            SetPrompt("Two orders this time. Press " + GameInput.InteractName + " again to stack the second box.");

        // the bell, the first time a faded memory comes close
        Enemy close = ClosestEnemy(6f);
        if (close != null && (bell == null || bell.TimesRung == 0))
        {
            bellNagTimer -= Time.deltaTime;
            if (bellNagTimer <= 0f) { Flash("Something's in the way! Press " + GameInput.BellName + " to ring your bell."); bellNagTimer = 3.5f; }
        }

        // crossing the street with a stack
        if (!curbTipShown && carried.Count > 0 && player != null)
        {
            bool steppingIntoRoad;
            if (TownMap.Instance != null) steppingIntoRoad = TownMap.SurfaceAt(FeetOf(player)) == 'r';
            else
            {
                float y = Mathf.Abs(player.position.y);
                steppingIntoRoad = y > StreetLayout.CurbY - 0.4f && y < StreetLayout.CurbY + 0.2f && !StreetLayout.OnCrosswalk(player.position.x) && player.position.y < 0.5f;
            }
            if (steppingIntoRoad)
            {
                curbTipShown = true;
                Flash("Stepping off the curb jolts the stack. The striped crosswalks are smooth.", 6f);
            }
        }

        // the last order: partway down the street, it just... ends
        Carried last = carried.Find(c => c.order.houseId == "mill_bridge");
        if (last != null && player != null && ReachedBridgeApproach())
            StartCoroutine(Blackout(2.2f));
    }

    // the town: partway down Mill Rd, with the bridge in sight. The old street: past blackoutX.
    bool ReachedBridgeApproach()
    {
        if (TownMap.Data == null) return player.position.x >= day.blackoutX;
        Vector2 a = TownMap.Data.bridgeApproach.V;
        Vector2 f = FeetOf(player);
        return f.x >= a.x && Mathf.Abs(f.y - a.y) < 4f;
    }

    static Vector2 FeetOf(Transform t)
    {
        PlayerMovement pm = t.GetComponent<PlayerMovement>();
        return pm != null ? pm.FeetPosition : (Vector2)t.position;
    }

    IEnumerator Blackout(float silence)
    {
        if (phase == Phase.Blackout) yield break;
        phase = Phase.Blackout;
        SetPlayerControl(false);
        notebook.Close();
        blackout.color = Color.black;          // no fade, no sound: just gone
        hudRoot.SetActive(false);
        AudioManager.StopMusic();
        yield return new WaitForSecondsRealtime(silence);

        GameState gs = GameState.Get();
        gs.inTutorial = false;
        gs.NewGame();                          // nothing from that night carries over
        PizzaStack.Clear();
        SceneManager.LoadScene(SceneNames.Game);
    }

    // in normal shifts: one reminder per shift if she never rings the bell with an enemy right there
    void UpdateBellReminder()
    {
        // first time she steps into the road with pizza (Mon/Tue): crosswalks are the safe way over
        bool inRoad = player != null && (TownMap.Instance != null
            ? TownMap.IsRoad(FeetOf(player))
            : Mathf.Abs(player.position.y) < StreetLayout.CurbY - 0.3f);
        if (!crosswalkTipShown && carried.Count > 0 && GameState.Get().data.currentDay <= 2 && inRoad)
        {
            crosswalkTipShown = true;
            bool onCrosswalk = TownMap.Instance != null ? TownMap.IsCrosswalk(FeetOf(player)) : StreetLayout.OnCrosswalk(player.position.x);
            Flash(onCrosswalk
                ? "Cars stop for you on the crosswalks."
                : "Cars won't stop if you jaywalk, and the curb jolts the stack. Use the crosswalks!", 5f);
        }

        if (bellTipShown || bell == null || bell.TimesRung > 0) return;
        if (ClosestEnemy(4.5f) != null)
        {
            bellTipShown = true;
            Flash("Press " + GameInput.BellName + " to ring your bell and scare it off!");
        }
    }

    // ---------------- helpers ----------------

    bool NearShop()
    {
        return shop != null && player != null && Vector2.Distance(player.position, shop.DoorPosition) < interactRange + 0.4f;
    }

    HouseVisual NearestHouse()
    {
        if (player == null) return null;
        HouseVisual best = null;
        float bestDist = interactRange;
        foreach (HouseVisual h in houses)
        {
            float d = Vector2.Distance(player.position, h.DoorPosition);
            if (d < bestDist) { bestDist = d; best = h; }
        }
        return best;
    }

    HouseVisual FindHouse(string id)
    {
        foreach (HouseVisual h in houses) if (h.houseId == id) return h;
        return null;
    }

    Enemy ClosestEnemy(float within)
    {
        if (player == null) return null;
        Enemy best = null;
        float bestDist = within;
        foreach (Enemy e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(player.position, e.transform.position);
            if (d < bestDist) { bestDist = d; best = e; }
        }
        return best;
    }

    void SetPlayerControl(bool on)
    {
        if (playerMovement != null) playerMovement.enabled = on;
        if (!on && playerBody != null) playerBody.linearVelocity = Vector2.zero;
    }

    // a flashed tip stays on top, and the normal prompt (like "press SPACE to deliver") shows under it
    void SetPrompt(string text)
    {
        if (messageTimer <= 0) prompt.text = text;
        else prompt.text = string.IsNullOrEmpty(text) ? message : message + "\n" + text;
    }

    void Flash(string text, float seconds = 3f)
    {
        message = text;
        messageTimer = seconds;
        prompt.text = text;
        HudPop.Pop(prompt, UIHelper.WarmLight, 0.12f);
    }

    static string Clock(float minutes)
    {
        int m = Mathf.FloorToInt(minutes) % (24 * 60);
        int hour = m / 60;
        string ampm = hour >= 12 ? "PM" : "AM";
        int h12 = hour % 12 == 0 ? 12 : hour % 12;
        return h12 + ":" + (m % 60).ToString("00") + " " + ampm;
    }

    // which part of town (the town) or which side of the street (the old street)
    static string SlipArea(HouseVisual house)
    {
        string area = TownMap.HouseArea(house.houseId);
        if (area != "") return " (" + area + ")";
        return house.DoorPosition.y > 0f ? " (north side)" : " (south side)";
    }

    string NotebookNotes()
    {
        SaveData d = GameState.Get().data;
        string s = day.name.ToUpper() + "   " + Clock(gameMinutes) + "\n";
        if (player != null && TownMap.Instance != null && TownMap.AreaAt(FeetOf(player)) != "") s += "Somewhere around " + TownMap.AreaAt(FeetOf(player)) + "\n";
        s += "Delivered " + delivered + " of " + day.orders.Count + "   Tips $" + d.tips + "\n";
        if (carried.Count > 0)
        {
            s += "Carrying:";
            foreach (Carried c in carried) s += "\n - " + c.order.food;
            s += "\n";
        }
        s += "\nMemories kept:";
        if (tutorial || d.memoryFragments.Count == 0) s += "\n (nothing yet)";
        else foreach (string f in d.memoryFragments) s += "\n - " + f;
        return s;
    }

    // ---------------- HUD ----------------

    void UpdateHud()
    {
        SaveData d = GameState.Get().data;
        clockText.text = Clock(gameMinutes);

        if (d.tips != lastTips)
        {
            tipsText.text = "$" + d.tips;
            if (lastTips >= 0) HudPop.Pop(tipsText, new Color(0.6f, 1f, 0.6f));
            lastTips = d.tips;
        }
        if (delivered != lastDelivered)
        {
            deliveredText.text = delivered + "/" + day.orders.Count + " delivered";
            if (lastDelivered >= 0) HudPop.Pop(deliveredText, UIHelper.WarmLight);
            lastDelivered = delivered;
        }
        int memories = tutorial ? 0 : d.memoryFragments.Count;
        if (memories != lastMemories)
        {
            for (int i = 0; i < memoryIcons.Length; i++)
                memoryIcons[i].sprite = UIArt.Get(i < memories ? "memory_full" : "memory_empty", Color.gray, 10, 12);
            if (lastMemories >= 0 && memories > 0) HudPop.Pop(memoryIcons[memories - 1], Color.white, 0.6f);
            lastMemories = memories;
        }

        // bell dial: dark wedge shrinks as it recharges, pops when it's ready again
        if (bell != null)
        {
            bellDial.fillAmount = bell.Ready ? 0f : bell.CooldownLeft / Mathf.Max(0.01f, bell.cooldown);
            bellKey.text = bell.Ready ? GameInput.BellName + "  READY" : GameInput.BellName;
            if (bell.Ready != bellWasReady)
            {
                bellIcon.color = bell.Ready ? Color.white : new Color(0.55f, 0.55f, 0.65f);
                if (bell.Ready) HudPop.Pop(bellIcon, UIHelper.WarmLight, 0.4f);
                bellWasReady = bell.Ready;
            }
        }

        // red edges pulse when the stack is about to fall
        float danger = 0f;
        if (stack != null && PizzaStack.HasPizza && !PizzaStack.Crushed && phase == Phase.Playing)
            danger = Mathf.Clamp01((Mathf.Abs(stack.Sway) - StackBalance.DangerZone) / (1f - StackBalance.DangerZone));
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 12f);
        dangerEdge.color = new Color(0.95f, 0.2f, 0.15f, danger * 0.55f * pulse);

        UpdateSlips();
        controlsText.text = "Move: WASD / stick   Steady: " + PlayerControls.SteadyName + "   Interact: " + GameInput.InteractName +
                            "   Bell: " + GameInput.BellName + "   Notebook: " + GameInput.PauseName;
    }

    void UpdateSlips()
    {
        HouseVisual near = NearestHouse();
        foreach (Carried c in carried)
        {
            if (c.slip == null) continue;
            bool atHouse = near != null && near == c.house;
            c.slip.localScale = Vector3.one * (atHouse ? 1.08f : 1f);

            // which way to walk (just a compass direction, she still has to read the clue to find the house)
            if (c.dirText != null && c.house != null && player != null)
            {
                Vector2 to = c.house.DoorPosition - (Vector2)player.position;
                if (TownMap.Instance != null)
                    c.dirText.text = atHouse ? "HERE" : to.magnitude < 3f ? "close" : TownMap.DirectionWord(player.position, c.house.DoorPosition);
                else
                    c.dirText.text = atHouse ? "HERE" : Mathf.Abs(to.x) < 3f ? "close" : to.x > 0 ? "east >" : "< west";
            }

            if (c.promised <= 0f) continue;
            float left = c.promised - c.elapsed;
            float frac = Mathf.Clamp01(left / c.promised);
            c.timerFill.fillAmount = frac;
            c.timerFill.color = frac > 0.5f ? new Color(0.4f, 0.8f, 0.4f) : frac > 0.2f ? new Color(0.95f, 0.75f, 0.25f) : new Color(0.9f, 0.3f, 0.25f);
            if (left >= 0f) c.timerText.text = Mathf.CeilToInt(left) + "s";
            else
            {
                c.timerText.text = "LATE";
                c.timerText.color = Color.Lerp(new Color(0.8f, 0.15f, 0.1f), new Color(1f, 0.5f, 0.4f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
                if (!c.wasLate) { c.wasLate = true; AudioManager.Play("wrong", 0.4f); HudPop.Pop(c.slip.GetComponent<Image>(), new Color(1f, 0.6f, 0.5f), 0.15f); }
            }
        }
    }

    void UpdateLabels()
    {
        if (cam == null) return;
        foreach (KeyValuePair<HouseVisual, Text> pair in labels)
        {
            Vector3 screen = cam.WorldToScreenPoint(pair.Key.LabelPosition);
            bool onScreen = screen.z > 0 && screen.x > -100 && screen.x < Screen.width + 100;
            pair.Value.enabled = onScreen;
            if (!onScreen) continue;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            pair.Value.rectTransform.anchoredPosition = local;

            bool isTarget = false;
            foreach (Carried c in carried)
                if (c.house == pair.Key && (tutorial || c.elapsed > hintAfterSeconds || OldBellShowing())) isTarget = true;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 6f);
            pair.Value.color = isTarget ? new Color(1f, 0.86f, 0.2f, pulse + 0.2f) : new Color(1f, 1f, 1f, 0.85f);
            pair.Value.text = isTarget ? "v " + pair.Key.displayName + " v" : pair.Key.displayName;
        }

        // tutorial arrow: over Corner Slice's door when she needs an order, otherwise hidden
        Vector2? target = null;
        if (tutorial && phase == Phase.Playing && carried.Count == 0 && shop != null && !NearShop()) target = shop.DoorPosition + new Vector2(0f, 3.2f);
        marker.enabled = target.HasValue;
        if (target.HasValue)
        {
            Vector3 screen = cam.WorldToScreenPoint(target.Value);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 local);
            marker.rectTransform.anchoredPosition = local + new Vector2(0f, 8f * Mathf.Sin(Time.time * 5f));
        }
    }

    // The Old Bell (tier 3 upgrade): every ring lights up where your orders go for a few seconds
    bool OldBellShowing()
    {
        return bell != null && Upgrades.Has("old_bell") && Time.time - bell.LastRingTime < 4f;
    }

    // ---------------- UI ----------------

    void BuildUI()
    {
        canvas = UIHelper.MakeCanvas(day.tint);     // tint = weather overlay for the day
        canvasRect = canvas.GetComponent<RectTransform>();

        foreach (HouseVisual h in houses)
        {
            Text label = UIHelper.Outlined(UIHelper.MakeText(canvas, h.displayName, Vector2.zero, 16, Color.white), 1.5f, 0.7f);
            labels[h] = label;
        }

        hudRoot = new GameObject("HUD", typeof(RectTransform));
        hudRoot.transform.SetParent(canvas.transform, false);
        UIHelper.Stretch((RectTransform)hudRoot.transform);
        Transform hud = hudRoot.transform;

        dangerEdge = UIHelper.MakeImage(hud, UIArt.Vignette, Vector2.zero, Vector2.zero, Color.clear);
        UIHelper.Stretch(dangerEdge.rectTransform);

        // top bar
        UIHelper.MakeImage(hud, null, new Vector2(0, 336), new Vector2(1400, 50), new Color(0.04f, 0.05f, 0.11f, 0.88f));
        UIHelper.MakeImage(hud, null, new Vector2(0, 310), new Vector2(1400, 3), new Color(UIHelper.Warm.r, UIHelper.Warm.g, UIHelper.Warm.b, 0.8f));
        UIHelper.MakeText(hud, day.name.ToUpper(), new Vector2(-520, 336), 22, UIHelper.Warm, UIHelper.Sign);
        clockText = UIHelper.MakeText(hud, "", new Vector2(-360, 336), 22, Color.white, UIHelper.Bold);
        UIHelper.MakeText(hud, "MEMORIES", new Vector2(-110, 336), 16, new Color(0.75f, 0.8f, 0.95f), UIHelper.Sign);
        memoryIcons = new Image[5];
        for (int i = 0; i < 5; i++)
            memoryIcons[i] = UIHelper.MakeImage(hud, UIArt.Get("memory_empty", Color.gray, 10, 12), new Vector2(-20 + i * 34, 336), new Vector2(30, 36), Color.white);
        tipsText = UIHelper.MakeText(hud, "", new Vector2(330, 336), 26, UIHelper.WarmLight, UIHelper.Bold);
        deliveredText = UIHelper.MakeText(hud, "", new Vector2(510, 336), 20, Color.white, UIHelper.Regular);

        // order slips (bottom left)
        GameObject area = new GameObject("Order Slips", typeof(RectTransform));
        area.transform.SetParent(hud, false);
        slipArea = (RectTransform)area.transform;
        slipArea.anchoredPosition = new Vector2(-468, -270);

        // bell dial (bottom right)
        UIHelper.MakeImage(hud, UIArt.Circle, new Vector2(570, -268), new Vector2(84, 84), new Color(0.04f, 0.05f, 0.11f, 0.85f));
        bellIcon = UIHelper.MakeImage(hud, UIArt.Get("bell", UIHelper.Warm), new Vector2(570, -266), new Vector2(56, 56), Color.white);
        bellDial = UIHelper.MakeImage(hud, UIArt.Circle, new Vector2(570, -268), new Vector2(84, 84), new Color(0.02f, 0.02f, 0.06f, 0.7f));
        bellDial.type = Image.Type.Filled;
        bellDial.fillMethod = Image.FillMethod.Radial360;
        bellDial.fillOrigin = (int)Image.Origin360.Top;
        bellDial.fillClockwise = false;
        bellKey = UIHelper.Outlined(UIHelper.MakeText(hud, "", new Vector2(570, -322), 16, Color.white, UIHelper.Bold));

        prompt = UIHelper.Outlined(UIHelper.MakeText(hud, "", new Vector2(0, -196), 22, Color.white, UIHelper.Bold));
        prompt.horizontalOverflow = HorizontalWrapMode.Wrap;      // long tips wrap instead of running under the slips
        prompt.rectTransform.sizeDelta = new Vector2(640, 60);
        controlsText = UIHelper.MakeText(hud, "", new Vector2(0, -342), 14, new Color(1f, 1f, 1f, 0.6f));
        areaBanner = UIHelper.Outlined(UIHelper.MakeText(hud, "", new Vector2(0, 252), 30, Color.clear, UIHelper.Sign), 2f, 0.9f);   // round 4: "BELL HILL"

        marker = UIHelper.Outlined(UIHelper.MakeText(hud, "v", Vector2.zero, 44, UIHelper.Warm, UIHelper.Bold), 3f);
        marker.enabled = false;

        // resident's note (paper)
        Image note = UIHelper.Outlined(Panel(new Vector2(0, 40), new Vector2(640, 250), UIHelper.Paper), 4f, 1f);
        notePanel = note.gameObject;
        noteTitle = Child(notePanel, UIHelper.MakeText(canvas, "", Vector2.zero, 26, new Color(0.47f, 0.24f, 0.08f)), new Vector2(0, 85));
        noteTitle.font = UIHelper.Bold;
        noteBody = Child(notePanel, UIHelper.MakeText(canvas, "", Vector2.zero, 22, new Color(0.16f, 0.12f, 0.08f)), new Vector2(0, 10));
        noteBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        noteBody.rectTransform.sizeDelta = new Vector2(560, 120);
        noteHint = UIHelper.Outlined(Child(notePanel, UIHelper.MakeText(canvas, "", Vector2.zero, 18, Color.white), new Vector2(0, -95)));
        notePanel.SetActive(false);

        introPanel = Panel(Vector2.zero, new Vector2(1400, 800), new Color(0.03f, 0.04f, 0.09f, 0.94f)).gameObject;
        introBody = Child(introPanel, UIHelper.MakeText(canvas, "", Vector2.zero, 26, Color.white), new Vector2(0, 40));
        introBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        introBody.rectTransform.sizeDelta = new Vector2(900, 360);
        introHint = Child(introPanel, UIHelper.MakeText(canvas, "", Vector2.zero, 22, new Color(1f, 0.86f, 0.3f)), new Vector2(0, -230));
        introPanel.SetActive(false);

        // full-screen black for fades and the tutorial's cut to black (always on top)
        blackout = UIHelper.MakeImage(canvas.transform, null, Vector2.zero, Vector2.zero, Color.clear);
        UIHelper.Stretch(blackout.rectTransform);
    }

    void BuildSlip(Carried c)
    {
        Image slip = UIHelper.MakeImage(slipArea, UIArt.Get("slip", UIHelper.Paper, 64, 24), Vector2.zero, new Vector2(300, 96), Color.white);
        c.slip = slip.rectTransform;
        c.slip.localRotation = Quaternion.Euler(0f, 0f, carried.Count % 2 == 0 ? 1.5f : -1.5f);
        Color ink = new Color(0.16f, 0.12f, 0.1f);

        Text title = UIHelper.MakeText(c.slip, c.order.food.ToUpper(), new Vector2(-8, 18), 18, ink, UIHelper.Bold);
        title.alignment = TextAnchor.MiddleLeft;
        title.rectTransform.sizeDelta = new Vector2(200, 22);       // leaves room for the east/west hint on the right
        title.rectTransform.anchoredPosition = new Vector2(-37, 22);
        title.horizontalOverflow = HorizontalWrapMode.Wrap;
        title.verticalOverflow = VerticalWrapMode.Truncate;   // shrink to one line instead of spilling onto the clue
        title.resizeTextForBestFit = true; title.resizeTextMinSize = 10; title.resizeTextMaxSize = 18;

        string where = c.house != null
            ? "House with " + c.order.clue + SlipArea(c.house)
            : char.ToUpper(c.order.clue[0]) + c.order.clue.Substring(1);
        Text clue = UIHelper.MakeText(c.slip, where, new Vector2(-12, -4), 16, ink, UIHelper.Regular);
        clue.alignment = TextAnchor.MiddleLeft;
        clue.rectTransform.sizeDelta = new Vector2(250, 32);  // room for two short lines
        clue.horizontalOverflow = HorizontalWrapMode.Wrap;
        clue.verticalOverflow = VerticalWrapMode.Truncate;
        clue.resizeTextForBestFit = true; clue.resizeTextMinSize = 11; clue.resizeTextMaxSize = 16;

        c.dirText = UIHelper.MakeText(c.slip, "", new Vector2(108, 22), 15, new Color(0.55f, 0.2f, 0.1f), UIHelper.Bold);
        c.dirText.rectTransform.sizeDelta = new Vector2(80, 20);

        if (c.promised > 0f)
        {
            UIHelper.MakeImage(c.slip, null, new Vector2(-30, -30), new Vector2(200, 8), new Color(0f, 0f, 0f, 0.2f));
            c.timerFill = UIHelper.MakeImage(c.slip, BellrumArt.White, new Vector2(-30, -30), new Vector2(200, 8), Color.green);   // Filled needs a sprite
            c.timerFill.type = Image.Type.Filled;
            c.timerFill.fillMethod = Image.FillMethod.Horizontal;
            c.timerText = UIHelper.MakeText(c.slip, "", new Vector2(110, -30), 16, ink, UIHelper.Bold);
            c.timerText.rectTransform.sizeDelta = new Vector2(60, 20);
        }
    }

    void LayoutSlips()
    {
        for (int i = 0; i < carried.Count; i++)
            if (carried[i].slip != null)
                carried[i].slip.anchoredPosition = new Vector2(0f, i * 104f);
    }

    Image Panel(Vector2 pos, Vector2 size, Color color)
    {
        Image img = new GameObject("Panel", typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(canvas.transform, false);
        img.color = color;
        img.raycastTarget = false;
        img.rectTransform.anchoredPosition = pos;
        img.rectTransform.sizeDelta = size;
        return img;
    }

    static Text Child(GameObject parent, Text t, Vector2 pos)
    {
        t.transform.SetParent(parent.transform, false);
        t.rectTransform.anchoredPosition = pos;
        t.raycastTarget = false;
        return t;
    }
}
