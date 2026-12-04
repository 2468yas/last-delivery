using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Put this on each house. It shows the vivid / normal / faded version
// from the saved memory score, and updates the moment a delivery changes it.
[RequireComponent(typeof(SpriteRenderer))]
public class HouseVisual : MonoBehaviour
{
    [Header("Save key (must be unique per house, and match StoryData)")]
    public string houseId = "june_14_elm";

    [Header("Shown in game")]
    public string displayName = "14 Elm St";     // address label above the house
    public string residentName = "June";         // who signs the note
    public bool labelBelow = false;              // south-side houses: address under the house, not on the sidewalk

    [Header("Legacy (old test street, not used by ShiftManager)")]
    public string goodMemory = "";
    public string badMemory = "";

    [Header("Art (leave empty to use colors on a placeholder square)")]
    public Sprite vividSprite;
    public Sprite normalSprite;
    public Sprite fadedSprite;
    public Color baseColor = new Color(0.18f, 0.82f, 0.78f);

    [Header("Where the player stands to deliver (relative to the house)")]
    public Vector2 doorOffset = new Vector2(0f, -1.6f);

    // every house in the open scene (so other scripts don't need to search for them)
    public static readonly List<HouseVisual> All = new List<HouseVisual>();

    SpriteRenderer sr;
    float glowTimer;     // > 0 while the bell's light is showing the vivid version

    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public Vector2 DoorPosition => (Vector2)transform.position + doorOffset;

    // top of the house, for the address label
    public Vector3 LabelPosition
    {
        get
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            float y = labelBelow ? sr.bounds.min.y - 0.35f : sr.bounds.max.y + 0.35f;
            return new Vector3(transform.position.x, y, 0f);
        }
    }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        GameState gs = GameState.Get();
        gs.HouseChanged += OnHouseChanged;
        gs.Changed += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (GameState.Instance == null) return;
        GameState.Instance.HouseChanged -= OnHouseChanged;
        GameState.Instance.Changed -= Refresh;
    }

    void OnHouseChanged(string id)
    {
        if (id == houseId) Refresh();
    }

    public void Refresh()
    {
        if (sr == null) return;
        if (glowTimer > 0f) return;   // the bell's light is on it, FlashVivid puts it back after
        MemoryState state = GameState.Get().GetHouseState(houseId);

        // Yasin: 7-stage art (faded3 ... vivid3) from Resources/Art/Houses, one look per score
        bool back = normalSprite != null ? normalSprite.name.EndsWith("_back") : labelBelow;
        Sprite stageArt = HouseStageArt.Get(houseId, GameState.Get().GetHouseScore(houseId), back);
        if (stageArt != null)
        {
            sr.sprite = stageArt;
            sr.color = Color.white;
            return;
        }

        Sprite art = state == MemoryState.Vivid ? vividSprite : state == MemoryState.Faded ? fadedSprite : normalSprite;
        if (art != null)
        {
            sr.sprite = art;
            sr.color = Color.white;
            return;
        }

        // placeholder look until the pixel art exists
        Color.RGBToHSV(baseColor, out float h, out float s, out float v);
        switch (state)
        {
            case MemoryState.Vivid:  sr.color = Color.HSVToRGB(h, Mathf.Min(1f, s * 1.3f), 1f); break;
            case MemoryState.Faded:  sr.color = Color.Lerp(baseColor, new Color(0.55f, 0.55f, 0.6f), 0.8f); break;
            default:                 sr.color = Color.HSVToRGB(h, s * 0.8f, v * 0.85f); break;
        }
    }

    // Ringing the bell lights up the houses around her: for a few seconds they show their vivid
    // version, then flicker back to how she really remembers them (PlayerBell calls this).
    public void FlashVivid(float seconds)
    {
        if (sr == null) return;
        bool already = glowTimer > 0f;
        glowTimer = Mathf.Max(glowTimer, seconds);
        Sprite bright = BrightestSprite();
        if (bright != null) sr.sprite = bright;
        sr.color = new Color(1f, 0.96f, 0.86f);
        if (!already) { StopAllCoroutines(); StartCoroutine(GlowThenFade()); }
    }

    IEnumerator GlowThenFade()
    {
        while (glowTimer > 0f)
        {
            glowTimer -= Time.deltaTime;
            yield return null;
        }
        // a short flicker between the bright memory and the real one
        for (int i = 0; i < 3; i++)
        {
            glowTimer = 0f; Refresh();
            yield return new WaitForSeconds(0.08f);
            Sprite bright = BrightestSprite();
            if (bright != null) sr.sprite = bright;
            yield return new WaitForSeconds(0.06f);
        }
        glowTimer = 0f;
        Refresh();
    }

    // Yasin's vivid3 stage art if it's there, otherwise the old vivid sprite
    Sprite BrightestSprite()
    {
        bool back = normalSprite != null ? normalSprite.name.EndsWith("_back") : labelBelow;
        Sprite stage = HouseStageArt.Get(houseId, 3, back);
        return stage != null ? stage : vividSprite;
    }

    // shows the delivery spot in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(DoorPosition, 0.4f);
    }
}
