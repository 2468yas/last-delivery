using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// end of shift screen: tips, memory fragment, then Save & Continue
public class ShiftSummary : MonoBehaviour
{
    static readonly string[] Days = { "", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };

    void Start()
    {
        GameState gs = GameState.Get();
        Canvas c = UIHelper.MakeCanvas(UIHelper.Night);
        Color ink = new Color(0.16f, 0.17f, 0.36f);

        // the end-of-shift receipt: a paper card in the same style as the residents' notes
        UIHelper.Outlined(UIHelper.MakeImage(c.transform, null, new Vector2(0, 30), new Vector2(820, 470), UIHelper.Paper), 4f, 1f);
        UIHelper.MakeImage(c.transform, null, new Vector2(0, 258), new Vector2(820, 14), new Color(0.78f, 0.2f, 0.18f));

        UIHelper.MakeText(c.transform, Days[gs.data.currentDay] + " shift complete", new Vector2(0, 200), 44, new Color(0.78f, 0.24f, 0.2f), UIHelper.Bold);
        UIHelper.MakeText(c.transform, "Tips this shift: $" + gs.shiftTips, new Vector2(0, 120), 30, ink);
        UIHelper.MakeText(c.transform, "Total tips: $" + gs.data.tips, new Vector2(0, 78), 30, ink);
        UIHelper.MakeText(c.transform, "Memories: " + gs.data.memoryFragments.Count + " / 5", new Vector2(0, 36), 30, new Color(0.85f, 0.45f, 0.15f), UIHelper.Bold);

        string frag = gs.shiftFragment == "" ? "No new memory this shift..." : "New memory: " + gs.shiftFragment;
        Text fragText = UIHelper.MakeText(c.transform, frag, new Vector2(0, -26), 24, new Color(0.35f, 0.33f, 0.45f));
        fragText.horizontalOverflow = HorizontalWrapMode.Wrap;
        fragText.rectTransform.sizeDelta = new Vector2(720, 70);

        if (gs.data.currentDay >= 5)
            UIHelper.MakeText(c.transform, "That was the last shift of the week.", new Vector2(0, -90), 24, ink);

        UIHelper.MakeButton(c, "Save & Continue", new Vector2(0, -150), SaveAndContinue);
    }

    void SaveAndContinue()
    {
        GameState gs = GameState.Get();
        bool weekOver = gs.data.currentDay >= 5;
        gs.NextDay();
        SaveManager.Save(gs.data);

        // after Friday go back to the title, otherwise shop then next shift
        SceneManager.LoadScene(weekOver ? SceneNames.Start : SceneNames.Shop);
    }
}
