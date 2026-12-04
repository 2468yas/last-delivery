using UnityEditor;
using UnityEngine;

// Yasin: if any art shows up blank or "missing" in the Console, run
// Tools > Last Delivery > Reimport All Art. It forces Unity to import every png under
// Resources/Art again with the pixel-art settings (PixelArtImporter).
public static class ReimportArt
{
    [MenuItem("Tools/Last Delivery/Reimport All Art")]
    public static void Run()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Art" });
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string g in guids)
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
        Debug.Log("Reimported " + guids.Length + " art files.");
    }
}
