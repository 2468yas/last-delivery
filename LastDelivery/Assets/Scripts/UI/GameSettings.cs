using UnityEngine;

// Player settings from the notebook (pause menu and main menu): music volume, sound volume
// and fullscreen. Kept in PlayerPrefs, not the save file, so they stay the same across New Games.
public static class GameSettings
{
    const string MusicKey = "ld_music", SfxKey = "ld_sfx";
    static bool loaded;
    static float music = 0.5f, sfx = 1f;

    // 0..1 as shown in the menu (50% music = the volume the game always had)
    public static float Music { get { Load(); return music; } set { music = Mathf.Clamp01(value); Save(); AudioManager.ApplyVolumes(); } }
    public static float Sfx { get { Load(); return sfx; } set { sfx = Mathf.Clamp01(value); Save(); AudioManager.ApplyVolumes(); } }

    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set => Screen.fullScreen = value;
    }

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        music = PlayerPrefs.GetFloat(MusicKey, 0.5f);
        sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
    }

    static void Save()
    {
        PlayerPrefs.SetFloat(MusicKey, music);
        PlayerPrefs.SetFloat(SfxKey, sfx);
        PlayerPrefs.Save();
    }
}
