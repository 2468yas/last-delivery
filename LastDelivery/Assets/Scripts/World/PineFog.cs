using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Final demo: the Pine Ave loop finally goes somewhere. Mist hangs over the far end of the loop;
// walking into it lets her out somewhere else in town, and where depends on the night
// (StoryData fogExit): halfway up Bell Hill early in the week, then the far side of Willow Pond,
// the bottom of Riverside, and on Friday right by Mill Bridge. It's a memory, not a real street.
// ShiftManager creates it in the town (not during the tutorial).
public class PineFog : MonoBehaviour
{
    public static readonly Vector2 Center = new Vector2(-44f, 0f);   // the far end of the loop
    public const float Radius = 1.8f;

    Vector2 exit;
    bool busy;
    float cooldown;
    Image fade;

    public static PineFog Create(Vector2 exit)
    {
        PineFog fog = new GameObject("Pine Ave Fog").AddComponent<PineFog>();
        fog.exit = exit;
        fog.Build();
        return fog;
    }

    void Build()
    {
        Sprite puff = Resources.Load<Sprite>("Art/Town/fog");
        for (int i = 0; i < 9; i++)
        {
            GameObject g = new GameObject("Mist");
            g.transform.SetParent(transform, false);
            g.transform.position = Center + Random.insideUnitCircle * 2.6f;
            g.transform.localScale = Vector3.one * Random.Range(1.6f, 2.4f);
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = puff;
            sr.sortingOrder = 7;
            sr.color = new Color(0.85f, 0.85f, 1f, 0.75f);
        }

        Canvas canvas = UIHelper.MakeCanvas(Color.clear, 45);
        canvas.transform.SetParent(transform, false);
        fade = UIHelper.MakeImage(canvas.transform, null, Vector2.zero, Vector2.zero, new Color(0.85f, 0.87f, 0.95f, 0f));
        UIHelper.Stretch(fade.rectTransform);
    }

    void Update()
    {
        // the mist drifts a little
        foreach (Transform t in transform)
            if (t.GetComponent<SpriteRenderer>() != null)
                t.position += new Vector3(Mathf.Sin(Time.time * 0.4f + t.GetSiblingIndex()) * 0.15f, 0f, 0f) * Time.deltaTime;

        if (cooldown > 0f) { cooldown -= Time.deltaTime; return; }
        PlayerMovement p = PlayerMovement.Instance;
        if (busy || p == null || !p.enabled || NotebookMenu.IsPaused) return;
        if (Vector2.Distance(p.FeetPosition, Center) < Radius) StartCoroutine(Through(p));
    }

    IEnumerator Through(PlayerMovement p)
    {
        busy = true;
        p.enabled = false;
        Rigidbody2D rb = p.GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = Vector2.zero;
        AudioManager.Play("dissolve", 0.8f);

        for (float t = 0f; t < 0.5f; t += Time.deltaTime) { fade.color = new Color(0.85f, 0.87f, 0.95f, t / 0.5f); yield return null; }

        // move her (feet land on the exit), and the camera with her
        Vector2 offset = (Vector2)p.transform.position - p.FeetPosition;
        Vector2 landing = TownMap.Data != null ? TownMap.ClampToWalkable(exit) : exit;
        if (rb != null) rb.position = landing + offset;
        p.transform.position = landing + offset;
        if (Camera.main != null) Camera.main.transform.position = new Vector3(landing.x, landing.y, Camera.main.transform.position.z);
        yield return new WaitForSeconds(0.3f);

        for (float t = 0f; t < 0.6f; t += Time.deltaTime) { fade.color = new Color(0.85f, 0.87f, 0.95f, 1f - t / 0.6f); yield return null; }
        fade.color = Color.clear;
        p.enabled = true;
        FloatingText.Spawn("...this isn't Pine Ave", landing + new Vector2(0f, 2.4f), new Color(0.8f, 0.85f, 1f));
        StackBalance stack = p.GetComponent<StackBalance>();
        if (stack != null && PizzaStack.HasPizza && !PizzaStack.Crushed) stack.Push(Random.value < 0.5f ? -0.2f : 0.2f);
        cooldown = 3f;
        busy = false;
    }
}
