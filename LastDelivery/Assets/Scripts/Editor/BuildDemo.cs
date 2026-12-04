using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Yasin: one click demo build. Tools > Last Delivery > Build Mac Demo
// Puts the game in last-delivery/Builds/ (git ignores it). Title screen goes first.
public static class BuildDemo
{
    [MenuItem("Tools/Last Delivery/Build Mac Demo")]
    public static void BuildMac()
    {
        ReimportArt.Run();   // make sure no art is blank in the build

        // title screen first, then the rest of the enabled scenes
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path)
            .OrderBy(p => p.EndsWith("StartScreen.unity") ? 0 : 1).ToArray();

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "../Builds/Mac/LastDelivery.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Mac demo build: " + report.summary.result + "  (" + report.summary.totalErrors + " errors)  -> Builds/Mac/LastDelivery.app");
    }
}
