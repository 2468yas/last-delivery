using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The pause menu is her delivery notebook (diegetic UI): ESC / P or START opens it during a shift.
//   Left page:  tonight's notes (day, time, orders, the memories she has kept so far, controls)
//   Right page: Resume, Settings, Main Menu (and "Skip ahead" during the tutorial shift)
//   Settings:   music volume, sound volume, fullscreen (saved in PlayerPrefs by GameSettings)
// The main menu reuses the same notebook for its Settings button (OpenSettingsOnly).
//
// Pausing sets Time.timeScale to 0, so the stack, cars, enemies and timers all stop.
// ShiftManager creates it at the start of a shift; nothing to set up in the scene.
public class NotebookMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    public static int ClosedFrame { get; private set; } = -1;   // so the SPACE that pressed Resume doesn't also pick up an order

    static readonly Color InkBlue = new Color(0.16f, 0.17f, 0.36f);
    static readonly Color InkRed = new Color(0.78f, 0.24f, 0.2f);

    // set by whoever creates the notebook
    public Func<string> leftPageText;          // in-game notes
    public Func<bool> canOpen;                 // e.g. not during a cut to black
    public bool showSkipTutorial;
    public Action onSkipTutorial;
    public Action onClosed;                    // main menu: settings closed

    bool inGame;
    bool settingsOnly;
    GameObject root, mainPage, settingsPage;
    Text leftHeader, leftBody;
    Button resumeButton, settingsButton, menuButton, skipButton, musicRow, sfxRow, fullRow, backRow;
    Text menuLabel;
    bool confirmMenu;

    // in a shift: a pause notebook
    public static NotebookMenu CreateInGame()
    {
        NotebookMenu m = Build(true);
        m.root.SetActive(false);
        return m;
    }

    // on the main menu: only the settings page, opened by its Settings button
    public static NotebookMenu CreateForMainMenu()
    {
        NotebookMenu m = Build(false);
        m.root.SetActive(false);
        return m;
    }

    static NotebookMenu Build(bool inGame)
    {
        Canvas canvas = UIHelper.MakeCanvas(Color.clear, 50);
        canvas.name = "Notebook Canvas";
        NotebookMenu m = canvas.gameObject.AddComponent<NotebookMenu>();
        m.inGame = inGame;

        m.root = new GameObject("Notebook", typeof(RectTransform));
        m.root.transform.SetParent(canvas.transform, false);
        UIHelper.Stretch((RectTransform)m.root.transform);

        Image dim = UIHelper.MakeImage(m.root.transform, null, Vector2.zero, Vector2.zero, new Color(0.02f, 0.02f, 0.06f, 0.7f));
        UIHelper.Stretch(dim.rectTransform);
        dim.raycastTarget = true;   // blocks clicks on whatever is behind

        // the notebook art is 260x160 pixels, drawn 4x
        Image book = UIHelper.MakeImage(m.root.transform, UIArt.Get("notebook", UIHelper.Paper, 260, 160), new Vector2(0, -10), new Vector2(1040, 640), Color.white);
        Transform b = book.transform;

        // ---- left page ----
        m.leftHeader = UIHelper.MakeText(b, "", new Vector2(-250, 262), 30, InkRed, UIHelper.Bold);
        m.leftBody = UIHelper.MakeText(b, "", new Vector2(-236, -10), 22, InkBlue);
        m.leftBody.alignment = TextAnchor.UpperLeft;
        m.leftBody.horizontalOverflow = HorizontalWrapMode.Wrap;
        m.leftBody.rectTransform.sizeDelta = new Vector2(400, 470);
        m.leftBody.lineSpacing = 1.25f;
        m.leftBody.verticalOverflow = VerticalWrapMode.Truncate;   // shrink to fit when she has lots of memories
        m.leftBody.resizeTextForBestFit = true;
        m.leftBody.resizeTextMinSize = 13;
        m.leftBody.resizeTextMaxSize = 22;

        // ---- right page: main ----
        m.mainPage = Page(b, "main");
        UIHelper.MakeText(m.mainPage.transform, inGame ? "Paused" : "Settings", new Vector2(250, 262), 30, InkRed, UIHelper.Bold);
        m.resumeButton = Row(m.mainPage.transform, "Resume", 150, m.Close);
        m.settingsButton = Row(m.mainPage.transform, "Settings", 70, m.ShowSettings);
        m.skipButton = Row(m.mainPage.transform, "Skip ahead", -10, () => { m.Close(); m.onSkipTutorial?.Invoke(); });
        m.menuButton = Row(m.mainPage.transform, "Main Menu", -90, m.MainMenuPressed);
        m.menuLabel = m.menuButton.GetComponent<Text>();

        // ---- right page: settings ----
        m.settingsPage = Page(b, "settings");
        UIHelper.MakeText(m.settingsPage.transform, "Settings", new Vector2(250, 262), 30, InkRed, UIHelper.Bold);
        m.musicRow = Row(m.settingsPage.transform, "", 150, () => m.Step(0, m.ClickSide(m.musicRow)));
        m.sfxRow = Row(m.settingsPage.transform, "", 70, () => m.Step(1, m.ClickSide(m.sfxRow)));
        m.fullRow = Row(m.settingsPage.transform, "", -10, () => { GameSettings.Fullscreen = !GameSettings.Fullscreen; m.fullscreenWanted = !m.fullscreenWanted; m.RefreshSettings(); });
        m.backRow = Row(m.settingsPage.transform, "Back", -90, m.SettingsBack);
        UIHelper.MakeText(m.settingsPage.transform, "left / right to change", new Vector2(250, -170), 18, new Color(0.4f, 0.4f, 0.5f));
        UIHelper.LinkVertical(m.musicRow, m.sfxRow, m.fullRow, m.backRow);
        m.settingsPage.SetActive(false);
        return m;
    }

    bool fullscreenWanted;   // Screen.fullScreen only changes next frame, so the label follows this

    static GameObject Page(Transform parent, string name)
    {
        GameObject page = new GameObject(name, typeof(RectTransform));
        page.transform.SetParent(parent, false);
        UIHelper.Stretch((RectTransform)page.transform);
        return page;
    }

    static Button Row(Transform parent, string label, float y, UnityEngine.Events.UnityAction onClick)
    {
        Button button = UIHelper.MakeTextButton(parent, label, new Vector2(250, y), 34, InkBlue, InkRed, UIHelper.Bold, onClick);
        button.GetComponent<Text>().rectTransform.sizeDelta = new Vector2(380, 54);
        return button;
    }

    // ---------------- open / close ----------------

    public void Open()
    {
        if (root.activeSelf) return;
        root.SetActive(true);
        if (inGame)
        {
            IsPaused = true;
            Time.timeScale = 0f;
            AudioManager.Duck(true);
            AudioManager.Play("note", 0.7f);
        }
        ShowMain();
    }

    public void OpenSettingsOnly()
    {
        settingsOnly = true;
        root.SetActive(true);
        leftHeader.text = "Controls";
        leftBody.text = ControlsText();
        mainPage.SetActive(false);
        ShowSettings();
    }

    public void Close()
    {
        if (!root.activeSelf) return;
        root.SetActive(false);
        settingsOnly = false;
        ClosedFrame = Time.frameCount;
        if (inGame)
        {
            IsPaused = false;
            Time.timeScale = 1f;
            AudioManager.Duck(false);
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        onClosed?.Invoke();
    }

    void OnDestroy()
    {
        // never leave the game frozen when the scene changes
        if (inGame && IsPaused) { IsPaused = false; Time.timeScale = 1f; AudioManager.Duck(false); }
    }

    void ShowMain()
    {
        confirmMenu = false;
        menuLabel.text = "Main Menu";
        leftHeader.text = "Tonight";
        leftBody.text = (leftPageText != null ? leftPageText() : "") + "\n\n" + ControlsText();
        skipButton.gameObject.SetActive(showSkipTutorial);
        settingsPage.SetActive(false);
        mainPage.SetActive(true);
        if (showSkipTutorial) UIHelper.LinkVertical(resumeButton, settingsButton, skipButton, menuButton);
        else
        {
            UIHelper.LinkVertical(resumeButton, settingsButton, menuButton);
            menuButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(250, -10);
        }
        UIHelper.Select(resumeButton);
    }

    void ShowSettings()
    {
        mainPage.SetActive(false);
        settingsPage.SetActive(true);
        fullscreenWanted = GameSettings.Fullscreen;
        RefreshSettings();
        UIHelper.Select(musicRow);
    }

    void SettingsBack()
    {
        if (settingsOnly) Close();
        else ShowMain();
    }

    void MainMenuPressed()
    {
        if (!confirmMenu)
        {
            confirmMenu = true;
            menuLabel.text = "Leave? (not saved)";
            return;
        }
        Close();
        Time.timeScale = 1f;
        GameState.Get().inTutorial = false;
        PizzaStack.Clear();
        SceneManager.LoadScene(SceneNames.Start);
    }

    // ---------------- settings ----------------

    // round 3 playtest: clicking a volume always went up. Now clicking the left half (the "<") turns it down,
    // the right half (">") turns it up. Keyboard / controller SUBMIT still turns it up.
    int ClickSide(Button row)
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasReleasedThisFrame && !mouse.leftButton.isPressed) return +1;
        RectTransform r = (RectTransform)row.transform;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(r, mouse.position.ReadValue(), null, out Vector2 local))
            return local.x < 0f ? -1 : +1;
        return +1;
    }

    void Step(int which, int dir)
    {
        if (which == 0) GameSettings.Music = Wrap(GameSettings.Music + 0.1f * dir);
        else
        {
            GameSettings.Sfx = Wrap(GameSettings.Sfx + 0.1f * dir);
            AudioManager.Play("coin", 0.8f);   // so you can hear the new volume
        }
        RefreshSettings();
    }

    static float Wrap(float v)
    {
        return Mathf.Clamp01(Mathf.Round(v * 10f) / 10f);   // stops at 0% and 100% (it used to wrap around, testers found it confusing)
    }

    void RefreshSettings()
    {
        musicRow.GetComponent<Text>().text = "<   Music  " + Mathf.RoundToInt(GameSettings.Music * 100) + "%   >";
        sfxRow.GetComponent<Text>().text = "<   Sounds  " + Mathf.RoundToInt(GameSettings.Sfx * 100) + "%   >";
        fullRow.GetComponent<Text>().text = "Fullscreen: " + (fullscreenWanted ? "On" : "Off");
    }

    // ---------------- input ----------------

    void Update()
    {
        bool open = root.activeSelf;

        if (inGame && GameInput.PausePressed())
        {
            if (open) Close();
            else if (canOpen == null || canOpen()) Open();
            return;
        }
        if (!open) return;

        if (GameInput.BackPressed() || (!inGame && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame))
        {
            if (settingsPage.activeSelf) SettingsBack();
            else Close();
            return;
        }

        // left / right changes the selected setting
        if (settingsPage.activeSelf && EventSystem.current != null)
        {
            int dir = HorizontalPressed();
            if (dir != 0)
            {
                GameObject sel = EventSystem.current.currentSelectedGameObject;
                if (sel == musicRow.gameObject) Step(0, dir);
                else if (sel == sfxRow.gameObject) Step(1, dir);
                else if (sel == fullRow.gameObject) fullRow.onClick.Invoke();
            }
        }
    }

    static int HorizontalPressed()
    {
        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;
        if ((k != null && (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame)) || (g != null && g.dpad.right.wasPressedThisFrame)) return 1;
        if ((k != null && (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame)) || (g != null && g.dpad.left.wasPressedThisFrame)) return -1;
        return 0;
    }

    static string ControlsText()
    {
        return "Move: WASD / stick\nSteady the stack: SHIFT / LB\nPick up, deliver: SPACE / A\nRing the bell: Q / X\nNotebook: ESC / START";
    }
}
