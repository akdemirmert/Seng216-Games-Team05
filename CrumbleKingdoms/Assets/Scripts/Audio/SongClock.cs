using System;
using UnityEngine;

// A song that a scene is cut to: it plays, it is the clock, and it has a pulse. Everything in such a scene reads the time from
// here, so every door, blow and fall lands on the music. The pulse (how loud the bass, the middle and the top are, 50 times a
// second) and the list of hits were measured from the recording beforehand (a .bytes file next to the song).
public abstract class SongClock : MonoBehaviour {
    public struct Beat { public float time, power; }

    // A recording and what was measured from it; loaded once.
    public class Recording {
        public AudioClip clip;
        public Beat[] beats = new Beat[0];
        byte[] pulse = new byte[0];
        int frames;

        public Recording(string song, string measured) {
            clip = Resources.Load<AudioClip>(song);
            if (clip != null) clip.LoadAudioData();
            TextAsset data = Resources.Load<TextAsset>(measured);
            if (data == null) return;
            byte[] b = data.bytes;
            frames = BitConverter.ToInt32(b, 0);
            int n = BitConverter.ToInt32(b, 4), at = 8 + frames * 3;
            pulse = new byte[frames * 3];
            Buffer.BlockCopy(b, 8, pulse, 0, pulse.Length);
            beats = new Beat[n];
            for (int i = 0; i < n; i++) beats[i] = new Beat { time = BitConverter.ToSingle(b, at + i * 8), power = BitConverter.ToSingle(b, at + i * 8 + 4) };
        }

        // 0..1: band 0 = bass, 1 = middle, 2 = top.
        public float At(int band, float t) {
            if (frames == 0) return 0f;
            float f = Mathf.Clamp(t * 50f, 0f, frames - 1.01f);
            int i = (int)f;
            return Mathf.Lerp(pulse[i * 3 + band], pulse[(i + 1) * 3 + band], f - i) / 255f;
        }
    }

    protected Recording recording;
    AudioSource source;
    bool started, resumed;
    float setAt;
    public float level = 1f;

    public float T { get; private set; }     // seconds into the song
    public float Dt { get; private set; }    // how much of it passed this frame
    public float Last => T - Dt;
    public float Low { get; private set; }   // 0..1: bass, middle, top, and the kick (jumps up with a hit, dies down)
    public float Mid { get; private set; }
    public float High { get; private set; }
    public float Kick { get; private set; }
    public event Action<float> Hit;          // a hit of the song, with its power 0..1

    protected static T Open<T>(string name, Recording r) where T : SongClock {
        T s = new GameObject(name).AddComponent<T>();
        s.recording = r;
        s.source = s.gameObject.AddComponent<AudioSource>();
        s.source.clip = r.clip;
        s.source.playOnAwake = false;
        s.source.spatialBlend = 0f;
        s.source.priority = 0;
        return s;
    }

    public void Play() {
        Music.TakeOver(End);
        started = true;
        T = 0f;
        source.volume = Volume;
        source.Play();
    }

    // Stops it for good (another song has begun).
    void End() {
        started = false;
        source.Stop();
        Destroy(gameObject);
    }

    void OnDestroy() { Music.Release(End); }

    float Volume => Mathf.Clamp01(GameSettings.MusicVolume * 1.5f) * level;

    public void Seek(float t) {
        T = t;
        Dt = 0f;
        if (source.clip != null) source.time = Mathf.Clamp(t, 0f, source.clip.length - 0.1f);
    }

    void Update() {
        if (!started) return;
        source.volume = Volume;
        if (TimeFX.Paused) { Dt = 0f; if (source.isPlaying) source.Pause(); return; }
        if (!source.isPlaying && source.clip != null && T < source.clip.length - 0.5f && source.clip.loadState == AudioDataLoadState.Loaded) { source.UnPause(); if (!source.isPlaying) { source.Play(); source.time = T; } }
        if (source.clip != null && source.clip.loadState == AudioDataLoadState.Loading) { Dt = 0f; return; }      // nothing begins before the song does
        // The clip is the clock; without sound the clock runs by itself. If the game stood still the picture catches up with the song, and a song that has fallen behind is set right.
        float own = T + Mathf.Min(Time.unscaledDeltaTime, 0.1f), heard = source.isPlaying && source.time > 0f ? source.time : -1f, was = T;
        T = heard < 0f || own - heard > 0.5f ? own : heard - own > 0.25f ? heard : Mathf.Max(was, Mathf.Lerp(own, heard, 0.4f));
        if (heard >= 0f && own - heard > 0.5f && Time.unscaledTime > setAt + 1f && T < source.clip.length - 0.5f) { source.time = T; setAt = Time.unscaledTime; }
        Dt = T - was;
        Low = recording.At(0, T);
        Mid = recording.At(1, T);
        High = recording.At(2, T);
        Kick = Mathf.MoveTowards(Kick, 0f, Dt * Mathf.Max(1.2f, Kick * 4.5f));
        foreach (Beat b in recording.beats) {
            if (b.time > T) break;
            if (b.time <= was) continue;
            Kick = Mathf.Max(Kick, b.power);
            Hit?.Invoke(b.power);
        }
        // It plays to its very end, battle or no battle; only then does the arena's own music come back.
        if (!resumed && source.clip != null && T > source.clip.length - 0.3f) {
            resumed = true;
            if (BattleManager.I != null && BattleManager.I.State != BattleState.Finished) Music.PlayBattle(Battleground.I != null ? ArenaTheme.Volcano : BattleManager.I.Setup.theme);
            Destroy(gameObject);
        }
    }
}
