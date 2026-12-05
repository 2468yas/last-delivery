using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: Corner Slice at night (diegetic). The menu is chalk on the shop's sandwich board,
// the neon sign flickers, it's raining, and she's waiting by the door with a stack of boxes,
// so players see where the pizzas come from before the game even starts.
//   Continue  loads the save
//   New Game  wipes the save and plays the short tutorial shift, then Monday
//   Settings  opens the notebook's settings page
//   Quit      (not in the browser build)
// The art is Resources/Art/UI/menu_storefront.png (320x180, drawn 4x) from tools/generate_ui_art.py.
public class StartScreen : MonoBehaviour
{
    static readonly Color Chalk = new Color(0.92f, 0.94f, 0.9f);
    static readonly Color ChalkHighlight = new Color(1f, 0.85f, 0.4f);
    static readonly Color NeonOrange = new Color(1f, 0.56f, 0.24f);
    static readonly Color NeonPink = new Color(1f, 0.38f, 0.72f);

    Canvas canvas;
    Text signText, openText;
    Image signGlow, openGlow, fade;
    Button continueButton, newGameButton, settingsButton, quitButton;
    Text newGameLabel;
    bool confirmNewGame, leaving;
    float signFlicker, openFlicker;
    NotebookMenu settings;
    RectTransform[] rain;
    float[] rainSpeed;

    // art pixel (x, y from the top-left of the 320x180 picture) -> canvas position
    static Vector2 Px(float x, float y) => new Vector2(x * 4f - 640f, 360f - y * 4f);

    void Start()
    {
        Time.timeScale = 1f;
        canvas = UIHelper.MakeCanvas(UIHelper.Night);
        Transform root = canvas.transform;

        UIHelper.MakeImage(root, UIArt.Get("menu_storefront", UIHelper.Night, 320, 180), Vector2.zero, new Vector2(1280, 720), Color.white);

        // neon: the shop sign and the OPEN sign in the window (they flicker in Update)
        signGlow = UIHelper.MakeImage(root, UIArt.SoftGlow, Px(120, 38), new Vector2(720, 150), new Color(NeonOrange.r, NeonOrange.g, NeonOrange.b, 0.35f));
        signText = UIHelper.MakeText(root, "CORNER SLICE", Px(120, 38), 46, NeonOrange, UIHelper.Sign);
        AddNeonEdge(signText, NeonOrange);
        openGlow = UIHelper.MakeImage(root, UIArt.SoftGlow, Px(162, 83), new Vector2(220, 110), new Color(NeonPink.r, NeonPink.g, NeonPink.b, 0.35f));
        openText = UIHelper.MakeText(root, "OPEN", Px(162, 83), 34, NeonPink, UIHelper.Sign);
        AddNeonEdge(openText, NeonPink);

        UIHelper.Outlined(UIHelper.MakeText(root, "LAST DELIVERY", Px(120, 12), 56, UIHelper.WarmLight, UIHelper.Bold), 4f, 1f);

        // chalk menu on the sandwich board
        UIHelper.MakeText(root, "TONIGHT", Px(268, 86), 22, new Color(0.8f, 0.85f, 0.8f), UIHelper.Sign);
        bool hasSave = SaveManager.HasSave();
        continueButton = ChalkButton(root, "Continue", 97, Continue);
        continueButton.interactable = hasSave;
        newGameButton = ChalkButton(root, "New Game", 106, NewGame);
        newGameLabel = newGameButton.GetComponent<Text>();
        settingsButton = ChalkButton(root, "Settings", 115, OpenSettings);
        bool canQuit = Application.platform != RuntimePlatform.WebGLPlayer;
        if (canQuit) quitButton = ChalkButton(root, "Quit", 124, Application.Quit);

        // arrow keys / d-pad move between the buttons you can actually press
        var nav = new System.Collections.Generic.List<Selectable>();
        if (hasSave) nav.Add(continueButton);
        nav.Add(newGameButton);
        nav.Add(settingsButton);
        if (canQuit) nav.Add(quitButton);
        UIHelper.LinkVertical(nav.ToArray());

        if (hasSave)
        {
            SaveData d = SaveManager.Load();
            string[] days = { "", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
            UIHelper.MakeText(root, days[Mathf.Clamp(d.currentDay, 1, 5)] + "  -  $" + d.tips, Px(268, 134), 16, new Color(0.75f, 0.8f, 0.75f));
        }
        UIHelper.Select(hasSave ? continueButton : newGameButton);

        UIHelper.MakeText(root, "Yasin Maow & Shubh Malhotra  -  CSS 385", new Vector2(420, -344), 14, new Color(1f, 1f, 1f, 0.45f));

        BuildRain(root);
        fade = UIHelper.MakeImage(root, null, Vector2.zero, Vector2.zero, Color.black);
        UIHelper.Stretch(fade.rectTransform);
        fade.raycastTarget = false;
        StartCoroutine(Fade(1f, 0f, 0.8f));

        settings = NotebookMenu.CreateForMainMenu();
        settings.onClosed = () => UIHelper.Select(settingsButton);

        AudioManager.PlayMusic("music_title");
    }

    Button ChalkButton(Transform root, string label, float y, UnityEngine.Events.UnityAction onClick)
    {
        Button b = UIHelper.MakeTextButton(root, label, Px(268, y), 28, Chalk, ChalkHighlight, UIHelper.Bold, onClick);
        b.GetComponent<Text>().rectTransform.sizeDelta = new Vector2(280, 36);
        return b;
    }

    static void AddNeonEdge(Text t, Color c)
    {
        Outline o = t.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(c.r, c.g, c.b, 0.45f);
        o.effectDistance = new Vector2(3f, -3f);
    }

    // ---------------- buttons ----------------

    void Continue()
    {
        if (leaving) return;
        GameState gs = GameState.Get();
        gs.LoadFromDisk();
        gs.inTutorial = false;
        StartCoroutine(Leave());
    }

    void NewGame()
    {
        if (leaving) return;
        if (SaveManager.HasSave() && !confirmNewGame)
        {
            confirmNewGame = true;
            newGameLabel.text = "Erase save?";
            return;
        }
        SaveManager.DeleteSave();
        GameState gs = GameState.Get();
        gs.NewGame();
        gs.inTutorial = true;      // the short late shift plays first
        StartCoroutine(Leave());
    }

    void OpenSettings()
    {
        if (leaving) return;
        settings.OpenSettingsOnly();
    }

    IEnumerator Leave()
    {
        leaving = true;
        AudioManager.Play("start");
        yield return Fade(0f, 1f, 0.7f);
        SceneManager.LoadScene(SceneNames.Game);
    }

    IEnumerator Fade(float from, float to, float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            t += Time.unscaledDeltaTime;
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, to);
    }

    // ---------------- neon flicker + rain ----------------

    void Update()
    {
        // the New Game confirmation goes away if you move off the button
        if (confirmNewGame && UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != newGameButton.gameObject)
        {
            confirmNewGame = false;
            newGameLabel.text = "New Game";
        }

        Flicker(ref signFlicker, signText, signGlow, NeonOrange, 0.35f);
        Flicker(ref openFlicker, openText, openGlow, NeonPink, 0.35f);

        for (int i = 0; i < rain.Length; i++)
        {
            Vector2 p = rain[i].anchoredPosition + new Vector2(-0.25f, -1f) * rainSpeed[i] * Time.unscaledDeltaTime;
            if (p.y < -380f) p = new Vector2(Random.Range(-660f, 700f), 380f);
            rain[i].anchoredPosition = p;
        }
    }

    // mostly on, sometimes a quick stutter, like an old neon tube
    static void Flicker(ref float timer, Text text, Image glow, Color color, float glowAlpha)
    {
        timer -= Time.unscaledDeltaTime;
        bool off = timer < 0f && timer > -0.08f;
        if (timer <= -0.08f) timer = Random.value < 0.3f ? Random.Range(0.05f, 0.2f) : Random.Range(1.5f, 5f);
        float hum = 0.92f + 0.08f * Mathf.Sin(Time.unscaledTime * 31f);
        text.color = off ? new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f) : color * hum;
        glow.color = new Color(color.r, color.g, color.b, off ? 0.05f : glowAlpha * hum);
    }

    void BuildRain(Transform root)
    {
        const int count = 90;
        rain = new RectTransform[count];
        rainSpeed = new float[count];
        for (int i = 0; i < count; i++)
        {
            Image drop = UIHelper.MakeImage(root, null, new Vector2(Random.Range(-660f, 700f), Random.Range(-380f, 380f)), new Vector2(2f, Random.Range(10f, 18f)), new Color(0.65f, 0.75f, 1f, Random.Range(0.15f, 0.35f)));
            drop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -14f);
            rain[i] = drop.rectTransform;
            rainSpeed[i] = Random.Range(520f, 760f);
        }
    }
}
