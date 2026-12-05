using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The shop between shifts (round 3): an upgrade board with 4 branches and 3 tiers.
// Tier 2 is a choice (buy one, lose the other), tier 3 needs memory fragments.
// The data lives in Upgrades.cs, this file is only the screen.
public class UpgradeShop : MonoBehaviour
{
    static readonly Color CardBuyable = new Color(1f, 0.62f, 0.25f);
    static readonly Color CardOwned = new Color(0.45f, 0.8f, 0.5f);
    static readonly Color CardPoor = new Color(0.62f, 0.5f, 0.38f);
    static readonly Color CardLocked = new Color(0.3f, 0.32f, 0.42f);

    readonly Dictionary<UpgradeInfo, Button> cards = new Dictionary<UpgradeInfo, Button>();
    Text moneyText, memoryText, detailTitle, detailBody;
    UpgradeInfo shown;

    void Start()
    {
        AudioManager.PlayMusic("music_shop");
        Canvas c = UIHelper.MakeCanvas(UIHelper.Night);
        Transform root = c.transform;

        UIHelper.Outlined(UIHelper.MakeText(root, "CORNER SLICE", new Vector2(0, 318), 40, new Color(1f, 0.56f, 0.24f), UIHelper.Sign), 3f, 0.6f);
        UIHelper.MakeText(root, "Sal's back room. Spend your tips before the next shift.", new Vector2(0, 282), 18, new Color(0.75f, 0.8f, 0.95f));
        moneyText = UIHelper.MakeText(root, "", new Vector2(-150, 248), 26, UIHelper.WarmLight, UIHelper.Bold);
        memoryText = UIHelper.MakeText(root, "", new Vector2(150, 248), 22, new Color(0.7f, 0.85f, 1f), UIHelper.Bold);

        float[] colX = { -465, -155, 155, 465 };
        for (int b = 0; b < Upgrades.Branches.Length; b++)
        {
            string branch = Upgrades.Branches[b];
            UIHelper.Outlined(UIHelper.MakeText(root, branch, new Vector2(colX[b], 208), 20, Color.white, UIHelper.Sign), 2f, 0.6f);

            int tier2Slot = 0;
            foreach (UpgradeInfo u in Upgrades.All)
            {
                if (u.branch != branch) continue;
                float y = u.tier == 1 ? 150 : u.tier == 2 ? 52 - tier2Slot++ * 88 : -140;
                MakeCard(root, u, new Vector2(colX[b], y));
            }
            // little "pick one" tag between the two tier 2 cards
            UIHelper.MakeText(root, "- pick one -", new Vector2(colX[b], 8), 13, new Color(1f, 1f, 1f, 0.55f), UIHelper.Regular);
            if (branch == "BUSINESS")
                UIHelper.MakeText(root, "(no tier 3 yet)", new Vector2(colX[b], -140), 14, new Color(1f, 1f, 1f, 0.35f), UIHelper.Regular);
        }

        // detail box: what the highlighted card does, the catch, and a line of flavor
        Image box = UIHelper.MakeImage(root, null, new Vector2(-150, -244), new Vector2(900, 70), new Color(0.03f, 0.04f, 0.09f, 0.9f));
        UIHelper.Outlined(box, 2f, 0.6f);
        detailTitle = UIHelper.MakeText(root, "", new Vector2(-150, -228), 18, UIHelper.WarmLight, UIHelper.Bold);
        detailTitle.rectTransform.sizeDelta = new Vector2(880, 24);
        detailBody = UIHelper.MakeText(root, "", new Vector2(-150, -254), 15, new Color(0.85f, 0.88f, 1f), UIHelper.Regular);
        detailBody.rectTransform.sizeDelta = new Vector2(880, 40);
        detailBody.horizontalOverflow = HorizontalWrapMode.Wrap;

        UIHelper.MakeText(root, "Every shift leaves you one memory. Tier III upgrades unlock as she remembers more.", new Vector2(0, -316), 15, new Color(1f, 1f, 1f, 0.55f), UIHelper.Regular);

        Button go = UIHelper.MakeButton(c, "Next Shift", new Vector2(480, -244), () => SceneManager.LoadScene(SceneNames.Game));
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(220, 60);

        Refresh();
        ShowDetail(Upgrades.All[0]);
    }

    void MakeCard(Transform root, UpgradeInfo u, Vector2 pos)
    {
        Button b = UIHelper.MakeButton(root, "", pos, () => TryBuy(u));
        b.name = u.id;
        b.transition = Selectable.Transition.None;      // we color the cards ourselves by state
        RectTransform r = b.GetComponent<RectTransform>();
        r.sizeDelta = new Vector2(290, u.tier == 2 ? 80 : 84);

        Text t = b.GetComponentInChildren<Text>();
        t.fontSize = 15;
        t.font = UIHelper.Regular;
        t.supportRichText = true;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.rectTransform.sizeDelta = new Vector2(276, 76);

        // mouse hover shows the details too (controller/keyboard uses selection)
        EventTrigger trigger = b.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => ShowDetail(u));
        trigger.triggers.Add(enter);

        cards[u] = b;
    }

    void Update()
    {
        GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (sel == null) return;
        foreach (KeyValuePair<UpgradeInfo, Button> pair in cards)
            if (pair.Value.gameObject == sel && shown != pair.Key) ShowDetail(pair.Key);
    }

    void TryBuy(UpgradeInfo u)
    {
        ShowDetail(u);
        if (Upgrades.Buy(u))
        {
            AudioManager.Play("coin");
            HudPop.Pop(cards[u].GetComponent<Image>(), Color.white, 0.25f);
            HudPop.Pop(moneyText, new Color(1f, 0.6f, 0.5f));
        }
        else AudioManager.Play("wrong", 0.5f);
        Refresh();
        ShowDetail(u);
    }

    void Refresh()
    {
        SaveData d = GameState.Get().data;
        moneyText.text = "Tips: $" + d.tips;
        memoryText.text = "Memories: " + d.memoryFragments.Count + " / 5";

        foreach (KeyValuePair<UpgradeInfo, Button> pair in cards)
        {
            UpgradeInfo u = pair.Key;
            UpgradeState s = Upgrades.StateOf(u);
            string status;
            Color col;
            switch (s)
            {
                case UpgradeState.Owned: status = "<b>OWNED</b>"; col = CardOwned; break;
                case UpgradeState.Buyable: status = "<b>$" + u.cost + "</b>"; col = CardBuyable; break;
                case UpgradeState.TooExpensive: status = "$" + u.cost; col = CardPoor; break;
                case UpgradeState.NeedsMemories: status = "needs " + u.memoriesNeeded + " memories"; col = CardLocked; break;
                case UpgradeState.LockedByChoice: status = "(other picked)"; col = CardLocked; break;
                default: status = "locked"; col = CardLocked; break;
            }
            Image img = pair.Value.GetComponent<Image>();
            img.color = col;
            Text t = pair.Value.GetComponentInChildren<Text>();
            bool dim = s == UpgradeState.LockedByChoice || s == UpgradeState.NeedsPrevious;
            t.color = dim ? new Color(0.75f, 0.77f, 0.85f) : UIHelper.Ink;
            string tierTag = u.tier == 3 ? "III " : u.tier == 2 ? "II " : "I ";
            t.text = "<b>" + tierTag + u.name + "</b>   " + status + "\n<size=13>" + u.effect + "</size>";
        }
    }

    void ShowDetail(UpgradeInfo u)
    {
        shown = u;
        detailTitle.text = u.name + "  -  " + u.effect;
        string body = "";
        UpgradeState st = Upgrades.StateOf(u);
        SaveData d = GameState.Get().data;
        if (st == UpgradeState.NeedsPrevious) body += "Buy a tier " + (u.tier - 1) + " " + u.branch.ToLower() + " upgrade first.   ";
        if (st == UpgradeState.TooExpensive) body += "You need $" + (u.cost - d.tips) + " more.   ";
        if (u.catchText != null) body += "Catch: " + u.catchText + ".   ";
        if (u.rival != null) body += "Buying this locks " + Upgrades.Find(u.rival).name + ".   ";
        if (u.memoriesNeeded > 0) body += "Unlocks with " + u.memoriesNeeded + " memories.   ";
        body += "\"" + u.flavor + "\"";
        detailBody.text = body;
    }
}
