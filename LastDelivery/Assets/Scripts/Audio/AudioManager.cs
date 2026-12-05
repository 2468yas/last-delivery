using System.Collections.Generic;
using UnityEngine;

// Plays sound effects and music from Assets/Resources/Audio by file name.
// No setup needed: the first call creates it, and it survives scene changes.
//   AudioManager.Play("knock");
//   AudioManager.PlayMusic("music_monday");   (music: tools/generate_music.py)
public class AudioManager : MonoBehaviour
{
    static AudioManager instance;

    AudioSource sfx;
    AudioSource music;
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();

    public static float MusicVolume = 0.35f;     // music at 100% on the settings slider
    static float duck = 1f;                      // quieter while the notebook is open

    static AudioManager Get()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<AudioManager>();
            instance.sfx = go.AddComponent<AudioSource>();
            instance.music = go.AddComponent<AudioSource>();
            instance.music.loop = true;
            instance.music.ignoreListenerPause = true;
            ApplyVolumes();
        }
        return instance;
    }

    // called by GameSettings when a slider moves
    public static void ApplyVolumes()
    {
        if (instance == null) return;
        instance.sfx.volume = GameSettings.Sfx;
        instance.music.volume = MusicVolume * 2f * GameSettings.Music * duck;
    }

    // the pause notebook makes the music quieter instead of stopping it
    public static void Duck(bool on)
    {
        duck = on ? 0.35f : 1f;
        ApplyVolumes();
    }

    public static void Play(string name, float volume = 1f)
    {
        AudioManager a = Get();
        AudioClip clip = a.Load(name);
        if (clip != null) a.sfx.PlayOneShot(clip, volume);
    }

    // keeps playing if the same track is already on (no restart between scenes)
    public static void PlayMusic(string name)
    {
        AudioManager a = Get();
        AudioClip clip = a.Load(name);
        if (clip == null || (a.music.clip == clip && a.music.isPlaying)) return;
        a.music.clip = clip;
        ApplyVolumes();
        a.music.Play();
    }

    public static void StopMusic()
    {
        if (instance != null) instance.music.Stop();
    }

    AudioClip Load(string name)
    {
        if (!cache.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Debug.LogWarning("AudioManager: no clip at Resources/Audio/" + name);
            cache[name] = clip;
        }
        return clip;
    }
}
