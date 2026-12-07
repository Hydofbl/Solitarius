using System.Collections.Generic;
using UnityEngine;

// Sound playback for the whole game. Clips live in Assets/Audio/Resources/Sfx and are loaded by name,
// so gameplay scripts need no AudioSource wiring in scenes or prefabs.
public static class Sfx
{
    const string MusicClip = "Music/mus_ambient_loop_72bpm_Ddorian";
    const float MusicVolume = 0.55f;
    const string RoomToneClip = "Music/amb_roomtone_ship_loop";
    const float RoomToneVolume = 1f;

    static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    static MusicDuck duck;

    static AudioClip Clip(string name)
    {
        if (!cache.TryGetValue(name, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Sfx/" + name);
            if (clip == null) Debug.LogWarning("Missing sound: " + name);
            cache[name] = clip;
        }
        return clip;
    }

    // 3D sound at a world position. Small pitch jitter keeps repeated sounds from feeling canned.
    public static void At(string name, Vector3 position, float volume = 1f, float pitchJitter = 0.04f)
    {
        Spawn(name, position, volume, pitchJitter, 1f, false);
    }

    // Sound on the listener itself (player actions such as teleport). persist: keeps playing through a scene load.
    public static void UI(string name, float volume = 1f, float pitchJitter = 0.02f, bool persist = false)
    {
        Spawn(name, Vector3.zero, volume, pitchJitter, 0f, persist);
    }

    static void Spawn(string name, Vector3 position, float volume, float pitchJitter, float spatialBlend, bool persist)
    {
        AudioClip clip = Clip(name);
        if (clip == null) return;

        var go = new GameObject("Sfx " + name);
        if (persist) Object.DontDestroyOnLoad(go);
        go.transform.position = position;
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.volume = volume;
        src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        src.spatialBlend = spatialBlend;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 3f;
        src.maxDistance = 60f;
        src.Play();
        Object.Destroy(go, Length(clip) / src.pitch + 0.1f);
    }

    // In a browser build a clip that is still loading reports no length yet; keep it long enough instead.
    const float LongestClip = 8f;
    static float Length(AudioClip clip) => clip.loadState == AudioDataLoadState.Loaded ? clip.length : LongestClip;

    // Picks one of several recorded variants, e.g. Variant("sfx_step_concrete_", 5) -> "..._03".
    static int lastVariant = -1;
    public static string Variant(string prefix, int count)
    {
        int i = Random.Range(0, count);
        if (count > 1 && i == lastVariant) i = (i + 1) % count;
        lastVariant = i;
        return prefix + (i + 1).ToString("00");
    }

    // Music plus a quiet ship room tone, started once and kept across scene loads.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartBeds()
    {
        // Load every effect up front: in the browser a clip otherwise loads on its first play and starts late.
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sfx"))
        {
            cache[clip.name] = clip;
            clip.LoadAudioData();
        }

        var go = new GameObject("Music");
        Object.DontDestroyOnLoad(go);
        AudioSource music = Loop(go, MusicClip, MusicVolume);
        Loop(go, RoomToneClip, RoomToneVolume);
        if (music != null)
        {
            duck = go.AddComponent<MusicDuck>();
            duck.Init(music, MusicVolume);
        }
    }

    // Lowers the music for a moment so a stinger is not played over whatever chord the loop is on.
    public static void DuckMusic(float hold) => duck?.Duck(hold);

    static AudioSource Loop(GameObject host, string path, float volume)
    {
        AudioClip clip = Resources.Load<AudioClip>(path);
        if (clip == null) return null;
        var src = host.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.volume = volume;
        src.spatialBlend = 0f;
        src.priority = 0;
        src.Play();
        return src;
    }

    class MusicDuck : MonoBehaviour
    {
        const float Level = 0.3f, Down = 0.25f, Up = 2.5f;
        AudioSource source;
        float full, until = -1f;

        public void Init(AudioSource s, float volume) { source = s; full = volume; }
        public void Duck(float hold) => until = Time.unscaledTime + hold;

        void Update()
        {
            bool ducked = Time.unscaledTime < until;
            float target = ducked ? full * Level : full;
            float rate = full * (1f - Level) / (ducked ? Down : Up);
            source.volume = Mathf.MoveTowards(source.volume, target, rate * Time.unscaledDeltaTime);
        }
    }
}
