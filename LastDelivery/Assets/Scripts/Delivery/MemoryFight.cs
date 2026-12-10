using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Final demo (Shubh): Friday's last order is a boss fight. Her stack can't fall (her resolve holds it),
// so the danger is her memories instead. Ghosts and wisps on Mill Rd and the bridge take one small,
// unimportant memory per hit (4 of them, shown under the top bar). When all 4 are gone, one of the warm
// memories she kept this week turns cold, which can change the ending, and the small ones come back.
//   - the first hit slows time and says exactly what happened (testers need to see the rule once)
//   - the first warm memory lost slows time even more, then shows that memory going cold
//   - a beaten ghost sometimes drops a memory back (DropChance): walk over it to get one back
// ShiftManager starts it when she takes the last order and ends it when the bridge goes.
public class MemoryFight : MonoBehaviour
{
    public const int Slots = 4;
    public const float DropChance = 0.35f;
    const float SafeSeconds = 1.5f;        // after a hit, nothing can take another one for a moment

    public static bool Active => Instance != null && Instance.active;
    static MemoryFight Instance;

    bool active;
    int left = Slots;
    int stolenCount, flips;
    float safeUntil;
    readonly List<string> lost = new List<string>();     // what the ghosts took (a dropped memory gives back the latest)
    readonly List<string> pool = new List<string>();

    StoryCards cards;
    Action<bool> setControl;
    GameObject root;
    Image[] icons;
    Text caption, bigText;
    float bigTimer;
    Coroutine slowMo;

    public static MemoryFight Begin(Transform hud, StoryCards cards, Action<bool> setControl)
    {
        MemoryFight f = new GameObject("Memory Fight").AddComponent<MemoryFight>();
        Instance = f;
        f.cards = cards;
        f.setControl = setControl;
        f.active = true;
        f.pool.AddRange(StoryData.SmallMemories);
        f.BuildHud(hud);
        return f;
    }

    public static void End()
    {
        if (Instance == null) return;
        Instance.active = false;
        if (Instance.root != null) Instance.root.SetActive(false);
        if (Instance.bigText != null) Instance.bigText.enabled = false;
        if (Instance.slowMo != null) Instance.StopCoroutine(Instance.slowMo);
        if (!NotebookMenu.IsPaused) Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (!NotebookMenu.IsPaused) Time.timeScale = 1f;
    }

    // ---------------- hits ----------------

    // a ghost or a wisp's bolt got her; returns false if nothing was taken (just after another hit)
    public static bool Steal(Vector2 from)
    {
        MemoryFight f = Instance;
        if (f == null || !f.active || StoryCards.Showing) return false;
        if (Time.unscaledTime < f.safeUntil) return false;
        f.safeUntil = Time.unscaledTime + SafeSeconds;

        string memory = f.TakeSmallMemory();
        f.lost.Add(memory);
        f.left--;
        f.stolenCount++;
        f.RefreshIcons(true);
        AudioManager.Play("dissolve");
        AudioManager.Play("monitor_beep", 0.4f);
        PlayerMovement p = PlayerMovement.Instance;
        if (p != null)
        {
            p.RumbleFor(0.4f, 0.8f, 0.3f);
            FloatingText.Spawn("forgot " + memory, p.FeetPosition + new Vector2(0f, 2.6f), new Color(0.75f, 0.85f, 1f));
        }
        f.caption.text = "Gone: " + memory;

        if (f.left <= 0) f.LoseWarmMemory();
        else if (f.stolenCount == 1)
            f.SlowMo(0.25f, 1.6f, "A ghost took a memory:  " + memory + "\n<size=20>Lose all four and a warm memory from this week turns cold. Ring the bell, keep moving!</size>");
        return true;
    }

    // a beaten ghost dropped one back
    public static void Refill(Vector3 at)
    {
        MemoryFight f = Instance;
        if (f == null || !f.active) return;
        AudioManager.Play("shard");
        if (f.left >= Slots) { FloatingText.Spawn("...", at + Vector3.up, new Color(1f, 0.85f, 0.55f)); return; }
        f.left++;
        string back = f.lost.Count > 0 ? f.lost[f.lost.Count - 1] : "something small";
        if (f.lost.Count > 0) f.lost.RemoveAt(f.lost.Count - 1);
        f.RefreshIcons(true);
        FloatingText.Spawn("remembered " + back, at + Vector3.up * 1.4f, new Color(1f, 0.85f, 0.55f));
        f.caption.text = "Back: " + back;
    }

    string TakeSmallMemory()
    {
        if (pool.Count == 0) pool.AddRange(StoryData.SmallMemories);
        int i = UnityEngine.Random.Range(0, pool.Count);
        string m = pool[i];
        pool.RemoveAt(i);
        return m;
    }

    // all four small ones gone: a warm memory from this week turns cold (the ending counts these)
    void LoseWarmMemory()
    {
        GameState gs = GameState.Get();
        List<int> warm = new List<int>();
        for (int d = 1; d <= 4; d++)
            if (gs.data.memoryFragments.Contains(StoryData.GetDay(d).goodMemory)) warm.Add(d);

        left = Slots;          // the small ones come back for the next round
        lost.Clear();
        if (warm.Count == 0)
        {
            RefreshIcons(true);
            SlowMo(0.3f, 1f, "There's nothing warm left for them to take.");
            return;
        }

        DayInfo day = StoryData.GetDay(warm[UnityEngine.Random.Range(0, warm.Count)]);
        int at = gs.data.memoryFragments.IndexOf(day.goodMemory);
        gs.data.memoryFragments[at] = day.badMemory;
        flips++;
        caption.text = "A warm memory turned cold";
        if (flips == 1) StartCoroutine(FirstColdMemory(day));
        else
        {
            RefreshIcons(true);
            SlowMo(0.3f, 1.2f, "A warm memory turned cold:\n<size=20>" + day.goodMemory + "</size>");
        }
    }

    // the first time: almost frozen, a heartbeat, then that night's memory on its own card, going cold
    IEnumerator FirstColdMemory(DayInfo day)
    {
        if (slowMo != null) StopCoroutine(slowMo);
        bigText.enabled = false;
        Time.timeScale = 0.08f;
        AudioManager.Play("monitor_beep", 0.7f);
        yield return new WaitForSecondsRealtime(0.9f);
        AudioManager.Play("monitor_beep", 0.5f);
        yield return new WaitForSecondsRealtime(1.2f);
        Time.timeScale = 1f;
        setControl?.Invoke(false);
        yield return cards.Play(
            StoryCards.Make(day.goodMemory, new Color(1f, 0.85f, 0.55f), new Color(0.28f, 0.16f, 0.06f, 0.96f), 2f, true, "A WARM MEMORY  (" + day.name.ToUpper() + ")", 30),
            StoryCards.Make(day.badMemory, new Color(0.7f, 0.78f, 1f), new Color(0.05f, 0.07f, 0.16f, 0.96f), 2.2f, false, "...TURNS COLD", 30),
            StoryCards.Make("Every time the ghosts take all four small memories, a warm one turns cold.\nThe warm memories decide how this ends.", Color.white, new Color(0f, 0f, 0f, 0.96f), 1.5f, false, "", 26));
        RefreshIcons(true);
        setControl?.Invoke(true);
        safeUntil = Time.unscaledTime + SafeSeconds;
    }

    // ---------------- slow motion + the big line in the middle ----------------

    void SlowMo(float scale, float realSeconds, string text)
    {
        if (slowMo != null) StopCoroutine(slowMo);
        slowMo = StartCoroutine(SlowMoRoutine(scale, realSeconds, text));
    }

    IEnumerator SlowMoRoutine(float scale, float realSeconds, string text)
    {
        bigText.text = text;
        bigText.enabled = true;
        bigTimer = realSeconds + 2.5f;
        if (!NotebookMenu.IsPaused) Time.timeScale = scale;
        float t = 0f;
        while (t < realSeconds)
        {
            t += Time.unscaledDeltaTime;
            if (!NotebookMenu.IsPaused && !StoryCards.Showing) Time.timeScale = Mathf.Lerp(scale, 1f, Mathf.Clamp01((t - realSeconds * 0.7f) / (realSeconds * 0.3f)));
            yield return null;
        }
        if (!NotebookMenu.IsPaused) Time.timeScale = 1f;
        slowMo = null;
    }

    void Update()
    {
        if (bigText == null || !bigText.enabled) return;
        bigTimer -= Time.unscaledDeltaTime;
        bigText.color = new Color(0.85f, 0.92f, 1f, Mathf.Clamp01(bigTimer / 0.6f));
        if (bigTimer <= 0f) bigText.enabled = false;
    }

    // ---------------- HUD: four small memories under the top bar ----------------

    void BuildHud(Transform hud)
    {
        root = new GameObject("Memory Fight HUD", typeof(RectTransform));
        root.transform.SetParent(hud, false);
        UIHelper.MakeImage(root.transform, null, new Vector2(0, 270), new Vector2(330, 74), new Color(0.04f, 0.05f, 0.11f, 0.8f));
        UIHelper.Outlined(UIHelper.MakeText(root.transform, "MEMORIES", new Vector2(0, 294), 16, new Color(0.8f, 0.88f, 1f), UIHelper.Sign));
        icons = new Image[Slots];
        for (int i = 0; i < Slots; i++)
            icons[i] = UIHelper.MakeImage(root.transform, UIArt.Get("memory_full", Color.gray, 10, 12), new Vector2(-75 + i * 50, 266), new Vector2(30, 36), Color.white);
        caption = UIHelper.Outlined(UIHelper.MakeText(root.transform, "Don't let the ghosts touch you", new Vector2(0, 232), 15, new Color(1f, 1f, 1f, 0.8f), UIHelper.Regular));
        caption.rectTransform.sizeDelta = new Vector2(500, 22);

        bigText = UIHelper.Outlined(UIHelper.MakeText(hud, "", new Vector2(0, 90), 30, Color.white, UIHelper.Bold), 2f, 1f);
        bigText.supportRichText = true;
        bigText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bigText.rectTransform.sizeDelta = new Vector2(900, 160);
        bigText.enabled = false;
        RefreshIcons(false);
    }

    void RefreshIcons(bool pop)
    {
        for (int i = 0; i < Slots; i++)
        {
            bool full = i < left;
            icons[i].sprite = UIArt.Get(full ? "memory_full" : "memory_empty", Color.gray, 10, 12);
            icons[i].color = full ? new Color(1f, 0.9f, 0.7f) : new Color(0.5f, 0.55f, 0.7f, 0.7f);
        }
        if (pop) HudPop.Pop(icons[Mathf.Clamp(left == Slots ? Slots - 1 : left, 0, Slots - 1)], Color.white, 0.5f);
    }
}
