using System.Collections.Generic;
using UnityEngine;

// The run through the cathedral: the pace (how far along the course the song has got), the floor with its pits, the ledges,
// and everything that stands, swings, falls or burns on the way. The course is laid anew every time: sixteen kinds of
// obstacle (CathedralObstacles.cs), half of them dangerous, the others only in the way, each placed on a hit of the song.
public class CathedralRun : MonoBehaviour {
    const float T0 = 30f, T1 = 80f, Step = 0.01f;

    public CathedralSong song;
    public CathedralLight lighting;
    public CathedralCamera cam;
    public CathedralHall hall;
    public CathedralRunner runner;
    public Fortress master, victim;
    public readonly List<Hazard> Hazards = new List<Hazard>();
    public readonly List<Vector4> Ledges = new List<Vector4>();      // x from, x to, height
    readonly List<Vector2> pits = new List<Vector2>();
    readonly List<Hazard> waiting = new List<Hazard>();              // laid, but still far ahead
    float[] pace;
    public bool over;
    public int Hits { get; private set; }
    public float Taken { get; private set; }
    public event System.Action<float> Struck;

    public static CathedralRun Create(Transform stage, CathedralSong song, CathedralLight light, CathedralCamera cam, Fortress master, Fortress victim) {
        CathedralRun r = EmpressKit.Pivot("Run", stage, Vector3.zero).gameObject.AddComponent<CathedralRun>();
        r.song = song; r.lighting = light; r.cam = cam; r.master = master; r.victim = victim;
        r.Measure();
        r.runner = new CathedralRunner(r, victim);
        r.Lay();
        r.hall = CathedralHall.Build(r);
        return r;
    }

    // ------------------------------------------------------------------ pace
    static float Speed(float t) {
        if (t < CathedralSong.Drop - 0.5f) return 0f;
        if (t < CathedralSong.Drop) return Mathf.Lerp(0f, 9.4f, (t - CathedralSong.Drop + 0.5f) * 2f);
        if (t < CathedralSong.Hush) return Mathf.Lerp(9.4f, 10.8f, (t - CathedralSong.Drop) / (CathedralSong.Hush - CathedralSong.Drop));
        if (t < CathedralSong.Second - 0.4f) return Mathf.Lerp(10.8f, 4.4f, Mathf.Clamp01((t - CathedralSong.Hush) * 1.4f));
        return Mathf.Lerp(4.4f, 12f, Mathf.Clamp01((t - CathedralSong.Second + 0.4f) * 2.5f));
    }

    void Measure() {
        pace = new float[Mathf.CeilToInt((T1 - T0) / Step) + 1];
        for (int i = 1; i < pace.Length; i++) pace[i] = pace[i - 1] + Speed(T0 + i * Step) * Step;
    }

    public float PaceAt(float t) {
        float f = Mathf.Clamp((t - T0) / Step, 0f, pace.Length - 1.01f);
        int i = (int)f;
        return Mathf.Lerp(pace[i], pace[i + 1], f - i);
    }
    public float SpeedAt(float t) { return Speed(t); }
    public float Pace => PaceAt(song.T);

    // ------------------------------------------------------------------ laying the course
    public bool FloorAt(float x, float t) {
        foreach (Vector2 p in pits) if (x > p.x && x < p.y) return false;
        return true;
    }
    public void Pit(float from, float to) { pits.Add(new Vector2(from, to)); }
    public bool PitNear(float from, float to) { foreach (Vector2 p in pits) if (to > p.x && from < p.y) return true; return false; }
    public void Ledge(float from, float to, float y) { Ledges.Add(new Vector4(from, to, y, 0f)); }

    void Lay() {
        float t = CathedralSong.Drop + 1.7f;
        List<CathedralObstacles.Kind> last = new List<CathedralObstacles.Kind>();
        while (t < CathedralSong.End - 0.9f) {
            if (t > CathedralSong.Hush - 0.9f && t < CathedralSong.Second + 0.9f) { t = CathedralSong.Second + 1f; last.Clear(); continue; }
            float far = Mathf.InverseLerp(CathedralSong.Drop, CathedralSong.Hush, t);
            bool second = t > CathedralSong.Second;
            CathedralObstacles.Kind kind = CathedralObstacles.Pick(second ? 1f : far, last);
            float at = t;
            foreach (CathedralSong.Beat b in CathedralSong.Beats)        // jump on the hit: the thing itself stands a moment later
                if (b.power > 0.45f && b.time + 0.3f >= t - 0.04f && b.time + 0.3f < t + 0.3f) { at = b.time + 0.3f; break; }
            float busy = CathedralObstacles.Place(this, kind, PaceAt(at), at, second ? 1f : far);
            last.Add(kind);
            if (last.Count > 3) last.RemoveAt(0);
            t = at + busy + (second ? 0.58f : Mathf.Lerp(0.98f, 0.62f, far));
        }
    }

    // Hazards wait, unbuilt, until they are close to the picture.
    public void Lay(Hazard h) { h.blind = runner.Overlooks(); waiting.Add(h); }
    // Something thrown in now (the Musician's doing).
    public void Throw(Hazard h) { h.blind = runner.Overlooks(); h.Build(transform); Hazards.Add(h); }

    // ------------------------------------------------------------------ every frame
    void Update() {
        float t = song.T, dt = song.Dt, front = Pace;
        for (int i = waiting.Count - 1; i >= 0; i--)
            if (waiting[i].x - waiting[i].width < front + 26f) { waiting[i].Build(transform); Hazards.Add(waiting[i]); waiting.RemoveAt(i); }
        for (int i = Hazards.Count - 1; i >= 0; i--) {
            Hazard h = Hazards[i];
            h.Tick(t, dt, this);
            if (h.x + h.width < front - 22f || t > h.until) { h.Remove(); Hazards.RemoveAt(i); }
        }
        if (!over && t > CathedralSong.Drop - 0.5f && dt > 0f) runner.Run(t, dt);
    }

    // ------------------------------------------------------------------ what happens to him
    public void Jumped(CathedralRunner r) {
        MusicianSounds.Play(MusicianSounds.Jump, r.World, 0.35f);
        for (int i = 0; i < 4; i++) FxLayers.Dust.Emit(r.World + new Vector3(Random.Range(-0.4f, 0.2f), 0.1f, -0.4f), new Vector3(Random.Range(-3f, 0f), Random.Range(0.4f, 1.4f), 0f), Random.Range(0.5f, 0.9f), 0.5f, new Color(0.6f, 0.58f, 0.6f, 0.4f));
    }

    public void Landed(CathedralRunner r) {
        cam.Shake(0.05f);
        for (int i = 0; i < 6; i++) FxLayers.Dust.Emit(r.World + new Vector3(Random.Range(-0.5f, 0.5f), 0.1f, -0.4f), new Vector3(Random.Range(-4f, 3f), Random.Range(0.3f, 1.2f), 0f), Random.Range(0.5f, 1f), 0.55f, new Color(0.6f, 0.58f, 0.6f, 0.45f));
    }

    public void Dashed(CathedralRunner r) {
        MusicianSounds.Play(MusicianSounds.Dash, r.World, 0.7f);
        lighting.warp = Mathf.Max(lighting.warp, 0.35f);
        for (int i = 0; i < 9; i++) FxLayers.Ray.Emit(r.World + new Vector3(Random.Range(-1f, 0.4f), Random.Range(0.1f, 2f), -0.5f), new Vector3(Random.Range(5f, 10f), 0f, 0f), Random.Range(0.08f, 0.2f), 0.25f, new Color(0.75f, 0.85f, 1f));
    }

    public void Hurt(CathedralRunner r, float amount, Hazard by, bool fell, bool caught) {
        Hits++;
        Taken += amount;
        if (by != null) by.OnHit(this);
        victim.commander.shield = null;                                  // what protects him outside does not reach in here
        victim.commander.ApplyDamage(new DamageInfo(amount, DamageType.Magic, victim.commander.AimPoint, master));
        Vector3 p = r.World + Vector3.up * 1.1f;
        MusicianSounds.Play(MusicianSounds.Chord, p, 0.5f, 1.4f);
        SFX.Play(SoundId.Hurt, p, 0.8f);
        cam.Shake(0.5f);
        cam.Roll(Random.value < 0.5f ? 3f : -3f);
        lighting.warp = Mathf.Max(lighting.warp, 0.55f);
        VFX.ScreenFlash(new Color(0.8f, 0.02f, 0.02f, 0.26f), 0.28f);
        VFX.Sparks(p, new Color(1f, 0.35f, 0.2f), 16);
        CathedralText.Spawn(p + Vector3.up * 1.3f, "-" + Mathf.RoundToInt(amount), new Color(1f, 0.32f, 0.26f), 1f);
        if (caught) CathedralText.Spawn(p + new Vector3(1f, 2.1f, 0f), "TOO SLOW!", new Color(1f, 0.75f, 0.4f), 0.6f);
        Struck?.Invoke(amount);
        if (!victim.CommanderAlive) over = true;
    }
}

// Numbers and words that hang in the picture for a moment.
public class CathedralText : MonoBehaviour {
    TMPro.TextMeshPro label;
    float t;

    public static void Spawn(Vector3 at, string text, Color color, float size) {
        GameAssets a = GameAssets.I;
        if (a == null || a.fontBold == null) return;
        CathedralText c = new GameObject("Text").AddComponent<CathedralText>();
        c.transform.position = at + Vector3.back * 1.5f;
        c.label = c.gameObject.AddComponent<TMPro.TextMeshPro>();
        c.label.font = a.fontBold;
        if (a.fontBoldOutline != null) c.label.fontSharedMaterial = a.fontBoldOutline;
        c.label.text = text;
        c.label.color = color;
        c.label.fontSize = 11f * size;
        c.label.alignment = TMPro.TextAlignmentOptions.Center;
        c.label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        c.label.sortingOrder = 30;
        c.label.rectTransform.sizeDelta = new Vector2(14f, 3f);
    }

    void Update() {
        t += TimeFX.Paused ? 0f : Time.unscaledDeltaTime;
        if (t > 0.9f) { Destroy(gameObject); return; }
        transform.position += new Vector3(5f, 2.6f * (1f - t), 0f) * Time.unscaledDeltaTime;
        transform.localScale = Vector3.one * (1f + 0.6f * Mathf.Exp(-t * 12f));
        label.alpha = Mathf.Clamp01((0.9f - t) * 3f);
    }
}
