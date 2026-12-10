using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Full-screen story cards (final demo): the voice from her bedside between shifts, the memory
// she gets at clock out, and the ending. Text types out letter by letter; a card can't be
// skipped for its first couple of seconds (playtesters skipped every bit of story), then
// SPACE / A moves on. The bedside cards beep like a heart monitor.
public class StoryCards : MonoBehaviour
{
    public struct Card
    {
        public string text;
        public Color textColor;
        public Color background;
        public float minSeconds;
        public bool monitor;          // heart monitor beeps while it's up
        public int size;
        public string header;         // small line above the text ("A MEMORY")
    }

    public static bool Showing { get; private set; }

    Image bg;
    Text header, body, hint;

    public static StoryCards Create()
    {
        Canvas canvas = UIHelper.MakeCanvas(Color.clear, 60);
        canvas.name = "Story Cards";
        StoryCards s = canvas.gameObject.AddComponent<StoryCards>();
        s.bg = UIHelper.MakeImage(canvas.transform, null, Vector2.zero, Vector2.zero, Color.black);
        UIHelper.Stretch(s.bg.rectTransform);
        s.bg.raycastTarget = true;
        s.header = UIHelper.MakeText(canvas.transform, "", new Vector2(0, 150), 18, new Color(1f, 1f, 1f, 0.5f), UIHelper.Sign);
        s.body = UIHelper.MakeText(canvas.transform, "", new Vector2(0, 20), 30, Color.white, UIHelper.Regular);
        s.body.horizontalOverflow = HorizontalWrapMode.Wrap;
        s.body.rectTransform.sizeDelta = new Vector2(940, 300);
        s.body.lineSpacing = 1.2f;
        s.hint = UIHelper.MakeText(canvas.transform, "", new Vector2(0, -280), 20, new Color(1f, 0.86f, 0.4f, 0.8f), UIHelper.Bold);
        canvas.gameObject.SetActive(false);
        return s;
    }

    public static Card Make(string text, Color textColor, Color background, float minSeconds = 2.2f, bool monitor = false, string header = "", int size = 30)
    {
        return new Card { text = text, textColor = textColor, background = background, minSeconds = minSeconds, monitor = monitor, header = header, size = size };
    }

    // plays the cards one after another (uses unscaled time, so it works whatever else is happening)
    public IEnumerator Play(params Card[] cards)
    {
        Showing = true;
        gameObject.SetActive(true);
        foreach (Card c in cards)
        {
            bg.color = c.background;
            header.text = c.header ?? "";
            body.color = c.textColor;
            body.fontSize = c.size > 0 ? c.size : 30;
            body.text = "";
            hint.text = "";
            float t = 0f, beep = 0f;
            bool skipTyping = false;
            yield return null;   // don't take the key press that opened this card
            while (true)
            {
                t += Time.unscaledDeltaTime;
                int shown = skipTyping ? c.text.Length : Mathf.Min(c.text.Length, Mathf.FloorToInt(t * 38f));
                body.text = c.text.Substring(0, shown);
                if (c.monitor)
                {
                    beep -= Time.unscaledDeltaTime;
                    if (beep <= 0f) { AudioManager.Play("monitor_beep", 0.5f); beep = 1.1f; }
                }
                bool done = shown >= c.text.Length;
                bool canGo = done && t >= c.minSeconds;
                hint.text = canGo ? GameInput.InteractName + " to continue" : "";
                if (GameInput.InteractPressed())
                {
                    if (!done) skipTyping = true;
                    else if (canGo) break;
                }
                yield return null;
            }
        }
        gameObject.SetActive(false);
        Showing = false;
    }
}
