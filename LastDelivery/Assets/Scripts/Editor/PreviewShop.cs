using UnityEditor;
using UnityEditor.SceneManagement;

// Yasin: jump straight into the upgrade shop with some fake tips and memories, to check the layout.
// Nothing gets saved (the shop only saves when the next shift ends).
public static class PreviewShop
{
    [MenuItem("Tools/Last Delivery/Preview Shop (fake $250, 4 memories)")]
    static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/UpgradeShop.unity");
        SessionState.SetBool("LD_PreviewShop", true);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("LD_PreviewShop", false)) return;
            SessionState.SetBool("LD_PreviewShop", false);
            SaveData d = GameState.Get().data;
            d.tips = 250;
            for (int i = d.memoryFragments.Count; i < 4; i++) d.memoryFragments.Add("preview memory " + i);
            UnityEngine.SceneManagement.SceneManager.LoadScene(SceneNames.Shop);   // reload so the shop reads the fake numbers
        };
    }
}
